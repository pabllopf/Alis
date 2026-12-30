// --------------------------------------------------------------------------
//  File:TetrisDirector.cs
//  Alis: TETRIS BLOCK MASTER - ALIS ImmediateModeGame director: lifecycle, input, audio and session flow
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris screen enum
    /// </summary>
    public enum TetrisScreen { /// <summary>
/// The main menu tetris screen
/// </summary>
MainMenu, /// <summary>
/// The game modes tetris screen
/// </summary>
GameModes, /// <summary>
/// The challenges tetris screen
/// </summary>
Challenges, /// <summary>
/// The custom setup tetris screen
/// </summary>
CustomSetup, /// <summary>
/// The high scores tetris screen
/// </summary>
HighScores, /// <summary>
/// The statistics tetris screen
/// </summary>
Statistics, /// <summary>
/// The achievements tetris screen
/// </summary>
Achievements, /// <summary>
/// The settings tetris screen
/// </summary>
Settings, /// <summary>
/// The game tetris screen
/// </summary>
Game }
    /// <summary>
    /// The settings tab enum
    /// </summary>
    public enum SettingsTab { /// <summary>
/// The gameplay settings tab
/// </summary>
Gameplay, /// <summary>
/// The visuals settings tab
/// </summary>
Visuals, /// <summary>
/// The audio settings tab
/// </summary>
Audio, /// <summary>
/// The controls settings tab
/// </summary>
Controls }

    /// <summary>
    /// The floating text class
    /// </summary>
    internal sealed class FloatingText
    {
        /// <summary>
        /// The vy
        /// </summary>
        public float X, Y, VX, VY;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The scale
        /// </summary>
        public float Life, MaxLife, Scale;
        /// <summary>
        /// The color
        /// </summary>
        public Rgba Color;
    }

    /// <summary>
    /// The effect particle class
    /// </summary>
    internal sealed class EffectParticle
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
        public Rgba Color;
    }

    /// <summary>
    /// The line flash class
    /// </summary>
    internal sealed class LineFlash
    {
        /// <summary>
        /// The row
        /// </summary>
        public int Row;
        /// <summary>
        /// The max life
        /// </summary>
        public float Life, MaxLife;
        /// <summary>
        /// The color
        /// </summary>
        public Rgba Color;
    }

    /// <summary>
    /// The drop trail class
    /// </summary>
    internal sealed class DropTrail
    {
        /// <summary>
        /// The end
        /// </summary>
        public float X, YStart, YEnd;
        /// <summary>
        /// The max life
        /// </summary>
        public float Life, MaxLife;
        /// <summary>
        /// The color
        /// </summary>
        public Rgba Color;
    }

    /// <summary>
    /// The tetris director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class TetrisDirector : ImmediateModeGame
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
        /// The top bar height
        /// </summary>
        private const float TopBarHeight = 52f;

        /// <summary>
        /// The custom gravity speeds
        /// </summary>
        private static readonly double[] CustomGravitySpeeds = { 0.5, 0.75, 1.0, 1.25, 1.5, 2.0 };
        /// <summary>
        /// The custom lines per level options
        /// </summary>
        private static readonly int[] CustomLinesPerLevelOptions = { 5, 10, 15, 20 };
        /// <summary>
        /// The custom color cycle
        /// </summary>
        private static readonly int[] CustomColorCycle =
        {
            -1, 0x22D4FC, 0xFAD02E, 0xAA58F6, 0x46D66E, 0xF4424E, 0x3A70F6, 0xFC8C2A, 0xFFFFFF, 0x7A8498
        };

        /// <summary>
        /// The game configuration
        /// </summary>
        private readonly GameConfiguration _config = new GameConfiguration();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The game event
        /// </summary>
        private readonly List<GameEvent> _eventBuffer = new List<GameEvent>();
        /// <summary>
        /// The floating text
        /// </summary>
        private readonly List<FloatingText> _floating = new List<FloatingText>();
        /// <summary>
        /// The effect particle
        /// </summary>
        private readonly List<EffectParticle> _particles = new List<EffectParticle>();
        /// <summary>
        /// The line flash
        /// </summary>
        private readonly List<LineFlash> _lineFlashes = new List<LineFlash>();
        /// <summary>
        /// The drop trail
        /// </summary>
        private readonly List<DropTrail> _dropTrails = new List<DropTrail>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _newAchievementsThisRun = new List<string>();
        /// <summary>
        /// The random
        /// </summary>
        private readonly Random _rng = new Random(2026);

        /// <summary>
        /// The main menu
        /// </summary>
        private TetrisScreen _screen = TetrisScreen.MainMenu;
        /// <summary>
        /// The gameplay
        /// </summary>
        private SettingsTab _settingsTab = SettingsTab.Gameplay;
        /// <summary>
        /// The game
        /// </summary>
        private TetrisGame _game;
        /// <summary>
        /// The paused
        /// </summary>
        private bool _paused;
        /// <summary>
        /// The handled result
        /// </summary>
        private bool _handledResult;
        /// <summary>
        /// The last result
        /// </summary>
        private TetrisRunResult _lastResult;
        /// <summary>
        /// The last new high score
        /// </summary>
        private bool _lastNewHighScore;
        /// <summary>
        /// The block ui input
        /// </summary>
        private bool _blockUiInput;
        /// <summary>
        /// The soft drop held physical
        /// </summary>
        private bool _leftHeld, _rightHeld, _softDropHeldPhysical;
        /// <summary>
        /// The score filter
        /// </summary>
        private int _scoreFilter = -1;
        /// <summary>
        /// The stats filter
        /// </summary>
        private int _statsFilter = -1;

        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The screen fade
        /// </summary>
        private float _screenFade;
        /// <summary>
        /// The toast timer
        /// </summary>
        private float _toastTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _toastText = string.Empty;
        /// <summary>
        /// The flash
        /// </summary>
        private float _flash;
        /// <summary>
        /// The board shake
        /// </summary>
        private float _boardShake;
        /// <summary>
        /// The result delay
        /// </summary>
        private float _resultDelay;
        /// <summary>
        /// The result reveal
        /// </summary>
        private float _resultReveal;
        /// <summary>
        /// The hold flash
        /// </summary>
        private float _holdFlash;
        /// <summary>
        /// The next flash
        /// </summary>
        private float _nextFlash;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerTitle = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerSub = string.Empty;
        /// <summary>
        /// The banner max
        /// </summary>
        private float _bannerTimer, _bannerMax;
        /// <summary>
        /// The banner color
        /// </summary>
        private Rgba _bannerColor;
        /// <summary>
        /// The banner scale
        /// </summary>
        private float _bannerScale = 1f;

        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX, _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The left down
        /// </summary>
        private bool _leftPressed, _leftDown;
        /// <summary>
        /// The slider id
        /// </summary>
        private int _sliderId;
        /// <summary>
        /// The slider
        /// </summary>
        private float _sliderX, _sliderW;
        /// <summary>
        /// The slider max
        /// </summary>
        private double _sliderMin, _sliderMax;

        /// <summary>
        /// The rebind action
        /// </summary>
        private int _rebindAction = -1;

        /// <summary>
        /// The custom start level
        /// </summary>
        private int _customStartLevel = 1;
        /// <summary>
        /// The custom gravity index
        /// </summary>
        private int _customGravityIndex = 2;
        /// <summary>
        /// The custom goal lines
        /// </summary>
        private int _customGoalLines;
        /// <summary>
        /// The custom time limit
        /// </summary>
        private int _customTimeLimit;
        /// <summary>
        /// The custom lpl index
        /// </summary>
        private int _customLplIndex = 1;
        /// <summary>
        /// The custom hold
        /// </summary>
        private bool _customHold = true;
        /// <summary>
        /// The custom ghost
        /// </summary>
        private bool _customGhost = true;
        /// <summary>
        /// The custom modern scoring
        /// </summary>
        private bool _customModernScoring = true;
        /// <summary>
        /// The custom srs
        /// </summary>
        private bool _customSrs = true;

        /// <summary>
        /// The 
        /// </summary>
        private TetrominoType _prevType = TetrominoType.T;
        /// <summary>
        /// The spawn
        /// </summary>
        private RotationState _prevRotation = RotationState.Spawn;
        /// <summary>
        /// The prev ghost
        /// </summary>
        private int _prevX, _prevY, _prevGhostY;
        /// <summary>
        /// The 
        /// </summary>
        private TetrominoType _pendingDropType = TetrominoType.T;
        /// <summary>
        /// The spawn
        /// </summary>
        private RotationState _pendingDropRotation = RotationState.Spawn;
        /// <summary>
        /// The pending drop ghost
        /// </summary>
        private int _pendingDropX, _pendingDropY, _pendingDropGhostY;
        /// <summary>
        /// The pending drop valid
        /// </summary>
        private bool _pendingDropValid;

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
        public GameConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public TetrisGame Game => _game;
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public TetrisScreen Screen => _screen;
        /// <summary>
        /// Gets the value of the current settings tab
        /// </summary>
        public SettingsTab CurrentSettingsTab => _settingsTab;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => DesignW;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => DesignH;

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try { _config.Save(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        /// <summary>
        /// Gets the image using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        /// <summary>
        /// Toasts the text
        /// </summary>
        /// <param name="text">The text</param>
        private void Toast(string text)
        {
            _toastText = text ?? string.Empty;
            _toastTimer = 2.4f;
        }

        /// <summary>
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
        private void UpdateMusicTrack()
        {
            bool inGame = _screen == TetrisScreen.Game && _game != null && !_game.GameEnded;
            string wanted = inGame ? "Audio/music_game.wav" : "Audio/music_menu.wav";
            float factor = inGame ? 0.20f : 0.30f;
            float target = _config.Settings.MusicEnabled ? Math.Max(0f, Math.Min(100f, _config.Settings.MusicVolume)) * factor : 0f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted;
                    _lastMusicVolume = -1f;
                    if (target > 0.1f)
                    {
                        _music = CreateAudioSource(wanted, true, target);
                        _music.Play();
                        _musicReady = true;
                        _lastMusicVolume = target;
                    }
                }
                else if (_musicReady && Math.Abs(target - _lastMusicVolume) > 0.3f)
                {
                    if (target <= 0.1f) { _music.Stop(); _musicReady = false; _lastMusicVolume = target; }
                    else { _music.Volume = target; _lastMusicVolume = target; }
                }
                else if (!_musicReady && target > 0.1f)
                {
                    _music = CreateAudioSource(wanted, true, target);
                    _music.Play();
                    _musicReady = true;
                    _lastMusicVolume = target;
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Reads the pointer
        /// </summary>
        private void ReadPointer()
        {
            PointerState pointer = Context?.Pointer;
            _leftPressed = false;
            _leftDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
            }
            else _mouseValid = false;
        }

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 4.0f);
            if (_toastTimer > 0f) _toastTimer = Math.Max(0f, _toastTimer - deltaTime);
            if (_flash > 0f) _flash = Math.Max(0f, _flash - deltaTime * 2.6f);
            if (_boardShake > 0f) _boardShake = Math.Max(0f, _boardShake - deltaTime * 30f);
            ReadPointer();
            UpdateSliderDrag();

            if (_screen == TetrisScreen.Game && _game != null && !_paused)
            {
                if (_game.State == TetrisGameState.Playing)
                {
                    CapturePreviousPiece();
                    _game.Update(deltaTime);
                }
                ProcessGameEvents();
                UpdateEffects(deltaTime);
                if (_game.GameEnded && !_handledResult) HandleResult();
                if (_game.GameEnded && _handledResult)
                {
                    if (_resultDelay > 0f) _resultDelay = Math.Max(0f, _resultDelay - deltaTime);
                    else if (_resultReveal < 1f) _resultReveal = Math.Min(1f, _resultReveal + deltaTime * 5f);
                }
            }
            UpdateMusicTrack();
        }

        /// <summary>
        /// Updates the slider drag
        /// </summary>
        private void UpdateSliderDrag()
        {
            if (_sliderId == 0) return;
            if (!_leftDown)
            {
                _sliderId = 0;
                _config.Save();
                return;
            }
            if (_sliderW <= 0f) return;
            double fraction = Math.Max(0.0, Math.Min(1.0, (_mouseX - _sliderX) / _sliderW));
            ApplySliderValue(_sliderId, _sliderMin + (_sliderMax - _sliderMin) * fraction);
        }

        /// <summary>
        /// Applies the slider value using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="value">The value</param>
        private void ApplySliderValue(int id, double value)
        {
            TetrisSettings s = _config.Settings;
            switch (id)
            {
                case 1: s.MusicVolume = Math.Max(0, Math.Min(100, (int)Math.Round(value))); break;
                case 2: s.SfxVolume = Math.Max(0, Math.Min(100, (int)Math.Round(value))); break;
                case 3: s.DasSeconds = Math.Max(0.0, Math.Min(0.40, Math.Round(value, 3))); break;
                case 4: s.ArrSeconds = Math.Max(0.0, Math.Min(0.20, Math.Round(value, 3))); break;
                case 5: s.LockDelay = Math.Max(0.0, Math.Min(1.0, Math.Round(value, 2))); break;
                case 6: s.GhostOpacity = Math.Max(0.10, Math.Min(0.85, Math.Round(value, 2))); break;
            }
        }

        /// <summary>
        /// Captures the previous piece
        /// </summary>
        private void CapturePreviousPiece()
        {
            ActivePiece p = _game.Current;
            if (p == null) return;
            _prevType = p.Type;
            _prevRotation = p.Rotation;
            _prevX = p.X;
            _prevY = p.Y;
            _prevGhostY = _game.GhostY;
        }

        /// <summary>
        /// Processes the game events
        /// </summary>
        private void ProcessGameEvents()
        {
            if (_game == null) return;
            _eventBuffer.Clear();
            _game.DrainEvents(_eventBuffer);
            bool hardDropInBatch = false;
            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                GameEvent e = _eventBuffer[i];
                switch (e.Type)
                {
                    case GameEventType.PieceMoved:
                        Sfx("Audio/sfx_move.wav", 0.22f);
                        break;
                    case GameEventType.PieceRotated:
                        Sfx("Audio/sfx_rotate.wav", 0.55f);
                        break;
                    case GameEventType.InvalidAction:
                        break;
                    case GameEventType.SoftDrop:
                        Sfx("Audio/sfx_softdrop.wav", 0.60f);
                        break;
                    case GameEventType.HardDrop:
                        Sfx("Audio/sfx_harddrop.wav", 0.72f);
                        hardDropInBatch = true;
                        SpawnDropTrail();
                        _boardShake = Math.Max(_boardShake, 3f + Math.Min(4.5f, e.Points * 0.03f));
                        break;
                    case GameEventType.Hold:
                        Sfx("Audio/sfx_hold.wav", 0.65f);
                        _holdFlash = 1f;
                        break;
                    case GameEventType.PieceLocked:
                        if (!hardDropInBatch) Sfx("Audio/sfx_lock.wav", 0.55f);
                        hardDropInBatch = false;
                        _boardShake = Math.Max(_boardShake, 1.4f);
                        SpawnLockDust();
                        break;
                    case GameEventType.LineClear:
                        HandleLineClearEvent(e);
                        break;
                    case GameEventType.Tetris:
                        SpawnTetrisSparkles(e);
                        break;
                    case GameEventType.TSpin:
                        if (e.Lines == 0) HandleTSpinNoLine(e);
                        break;
                    case GameEventType.PerfectClear:
                        HandlePerfectClear(e);
                        break;
                    case GameEventType.LevelUp:
                        Sfx("Audio/sfx_levelup.wav", 0.75f);
                        ShowBanner("LEVEL " + _game.Level, "SPEED UP", _game.Level % 2 == 0 ? Palette.Accent : Palette.AccentSoft, 1.1f, 1.18f);
                        _flash = Math.Max(_flash, 0.28f);
                        break;
                    case GameEventType.GameOver:
                        Sfx("Audio/sfx_gameover.wav", 0.85f);
                        _boardShake = Math.Max(_boardShake, 8f);
                        ShowBanner(_game.Options.Mode == GameMode.Challenge ? "CHALLENGE FAILED" : "GAME OVER",
                            _game.Score.ToString("N0"), Palette.Negative, 1.4f, 1.16f);
                        break;
                    case GameEventType.Completed:
                        if (_game.ChallengeFailed)
                        {
                            Sfx("Audio/sfx_gameover.wav", 0.8f);
                            ShowBanner("CHALLENGE FAILED", _game.Options.Challenge != null ? _game.Options.Challenge.Name : string.Empty, Palette.Negative, 1.4f, 1.12f);
                        }
                        else
                        {
                            Sfx("Audio/sfx_complete.wav", 0.85f);
                            string title = _game.Options.Mode == GameMode.Challenge ? "CHALLENGE COMPLETE" : _game.TimeExpired ? "TIME UP" : _game.Options.GoalLines > 0 ? "GOAL COMPLETE" : "RUN COMPLETE";
                            ShowBanner(title, _game.Score.ToString("N0") + " PTS", Palette.Positive, 1.5f, 1.16f);
                            _flash = Math.Max(_flash, 0.42f);
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// Updates the effects using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEffects(float deltaTime)
        {
            for (int i = _floating.Count - 1; i >= 0; i--)
            {
                FloatingText ft = _floating[i];
                ft.Life -= deltaTime;
                if (ft.Life <= 0f) { _floating.RemoveAt(i); continue; }
                ft.X += ft.VX * deltaTime;
                ft.Y += ft.VY * deltaTime;
                ft.VY += 20f * deltaTime;
            }
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                EffectParticle p = _particles[i];
                p.Life -= deltaTime;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.X += p.VX * deltaTime;
                p.Y += p.VY * deltaTime;
                p.VY += 420f * deltaTime;
            }
            for (int i = _lineFlashes.Count - 1; i >= 0; i--)
            {
                _lineFlashes[i].Life -= deltaTime;
                if (_lineFlashes[i].Life <= 0f) _lineFlashes.RemoveAt(i);
            }
            for (int i = _dropTrails.Count - 1; i >= 0; i--)
            {
                _dropTrails[i].Life -= deltaTime;
                if (_dropTrails[i].Life <= 0f) _dropTrails.RemoveAt(i);
            }
            if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            if (_holdFlash > 0f) _holdFlash = Math.Max(0f, _holdFlash - deltaTime * 4.2f);
            if (_nextFlash > 0f) _nextFlash = Math.Max(0f, _nextFlash - deltaTime * 4.2f);
        }

        /// <summary>
        /// Clears the effects
        /// </summary>
        private void ClearEffects()
        {
            _leftHeld = false;
            _rightHeld = false;
            _softDropHeldPhysical = false;
            _floating.Clear();
            _particles.Clear();
            _lineFlashes.Clear();
            _dropTrails.Clear();
            _pendingDropValid = false;
            _flash = 0f;
            _boardShake = 0f;
            _bannerTimer = 0f;
            _bannerTitle = string.Empty;
            _bannerSub = string.Empty;
            _holdFlash = 0f;
            _nextFlash = 0f;
            _resultDelay = 0f;
            _resultReveal = 0f;
        }

        /// <summary>
        /// Shows the banner using the specified title
        /// </summary>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        /// <param name="color">The color</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="scale">The scale</param>
        private void ShowBanner(string title, string subtitle, Rgba color, float seconds, float scale)
        {
            _bannerTitle = title ?? string.Empty;
            _bannerSub = subtitle ?? string.Empty;
            _bannerColor = color;
            _bannerTimer = seconds;
            _bannerMax = seconds;
            _bannerScale = scale;
        }

        /// <summary>
        /// Adds the floating using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="life">The life</param>
        /// <param name="vx">The vx</param>
        /// <param name="vy">The vy</param>
        private void AddFloating(float x, float y, string text, Rgba color, float scale = 0.9f, float life = 1.0f, float vx = 0f, float vy = -34f)
        {
            _floating.Add(new FloatingText
            {
                X = x, Y = y, VX = vx, VY = vy, Text = text ?? string.Empty,
                Life = life, MaxLife = life, Color = color, Scale = scale
            });
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="colors">The colors</param>
        /// <param name="count">The count</param>
        /// <param name="speedMin">The speed min</param>
        /// <param name="speedMax">The speed max</param>
        private void SpawnBurst(float x, float y, Rgba[] colors, int count, float speedMin = 50f, float speedMax = 190f)
        {
            if (colors == null || colors.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                float speed = speedMin + (float)_rng.NextDouble() * (speedMax - speedMin);
                float life = 0.32f + (float)_rng.NextDouble() * 0.48f;
                _particles.Add(new EffectParticle
                {
                    X = x, Y = y, VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed - 40f,
                    Life = life, MaxLife = life, Size = 2.5f + (float)_rng.NextDouble() * 4.5f,
                    Color = colors[i % colors.Length]
                });
            }
        }

        /// <summary>
        /// Spawns the lock dust
        /// </summary>
        private void SpawnLockDust()
        {
            BoardMetrics(out float bx, out float by, out float tile);
            float cx = bx + TetrisBoard.Width * tile * 0.5f;
            float cy = by + TetrisBoard.VisibleHeight * tile - tile * 0.3f;
            Rgba dust = new Rgba(210, 222, 248, 170);
            for (int i = 0; i < 7; i++)
            {
                float vx = -70f + (float)_rng.NextDouble() * 140f;
                _particles.Add(new EffectParticle
                {
                    X = cx + (float)(_rng.NextDouble() - 0.5) * tile * 6f, Y = cy - (float)_rng.NextDouble() * tile * 2f,
                    VX = vx, VY = -40f - (float)_rng.NextDouble() * 60f, Life = 0.25f, MaxLife = 0.25f,
                    Size = 1.5f + (float)_rng.NextDouble() * 2.5f, Color = dust
                });
            }
        }

        /// <summary>
        /// Spawns the drop trail
        /// </summary>
        private void SpawnDropTrail()
        {
            BoardMetrics(out float bx, out float by, out float tile);
            TetrominoType dropType = _pendingDropValid ? _pendingDropType : _prevType;
            RotationState dropRotation = _pendingDropValid ? _pendingDropRotation : _prevRotation;
            int dropX = _pendingDropValid ? _pendingDropX : _prevX;
            int dropY = _pendingDropValid ? _pendingDropY : _prevY;
            int dropGhostY = _pendingDropValid ? _pendingDropGhostY : _prevGhostY;
            _pendingDropValid = false;
            Rgba color = ResolvePieceColor((int)dropType);
            BlockOffset[] blocks = Tetromino.GetBlocks(dropType, dropRotation);
            for (int i = 0; i < 4; i++)
            {
                int col = dropX + blocks[i].X;
                int startRow = dropY + blocks[i].Y;
                int endRow = dropGhostY + blocks[i].Y;
                if (startRow < TetrisBoard.HiddenRows) startRow = TetrisBoard.HiddenRows;
                if (endRow <= startRow) continue;
                float x = bx + (col + 0.5f) * tile;
                float yStart = by + (startRow - TetrisBoard.HiddenRows) * tile;
                float yEnd = by + (endRow - TetrisBoard.HiddenRows) * tile + tile;
                _dropTrails.Add(new DropTrail
                {
                    X = x, YStart = yStart, YEnd = yEnd, Life = 0.20f, MaxLife = 0.20f, Color = color
                });
            }
        }

        /// <summary>
        /// Handles the line clear event using the specified e
        /// </summary>
        /// <param name="e">The </param>
        private void HandleLineClearEvent(GameEvent e)
        {
            Rgba color = e.TSpin != TSpinKind.None ? Palette.AccentSoft : e.Lines >= 4 ? Palette.Accent : e.Lines == 3 ? new Rgba(255, 156, 220) : e.Lines == 2 ? new Rgba(102, 232, 158) : new Rgba(86, 214, 255);
            string title;
            if (e.TSpin == TSpinKind.Mini) title = "T-SPIN MINI" + (e.Lines > 0 ? " " + LineName(e.Lines) : string.Empty);
            else if (e.TSpin == TSpinKind.Full) title = "T-SPIN" + (e.Lines > 0 ? " " + LineName(e.Lines) : string.Empty);
            else title = e.Lines >= 4 ? "TETRIS!" : LineName(e.Lines);
            List<string> tags = new List<string>(2);
            if (e.BackToBack >= 2) tags.Add("BACK-TO-BACK x" + e.BackToBack);
            if (e.Combo >= 2) tags.Add("COMBO x" + e.Combo);
            string sub = tags.Count > 0 ? string.Join("  •  ", tags) + "  •  +" + e.Points.ToString("N0") : "+" + e.Points.ToString("N0") + " PTS";
            ShowBanner(title, sub, color, 1.15f, e.Lines >= 4 ? 1.34f : 1.16f);

            if (e.TSpin != TSpinKind.None) Sfx("Audio/sfx_tspin.wav", 0.86f);
            else if (e.Lines >= 4) Sfx("Audio/sfx_tetris.wav", 0.92f);
            else if (e.Lines == 3) Sfx("Audio/sfx_triple.wav", 0.86f);
            else if (e.Lines == 2) Sfx("Audio/sfx_double.wav", 0.82f);
            else Sfx("Audio/sfx_line.wav", 0.80f);

            BoardMetrics(out float bx, out float by, out float tile);
            int firstVisibleRow = -1;
            for (int row = 0; row < TetrisBoard.TotalHeight; row++)
            {
                if ((e.RowMask & (1 << row)) == 0) continue;
                if (row >= TetrisBoard.HiddenRows && firstVisibleRow < 0) firstVisibleRow = row;
                _lineFlashes.Add(new LineFlash { Row = row, Life = 0.30f, MaxLife = 0.30f, Color = color });
                if (row >= TetrisBoard.HiddenRows)
                {
                    float y = by + (row - TetrisBoard.HiddenRows + 0.5f) * tile;
                    for (int k = 0; k < 5; k++)
                    {
                        Rgba[] cols = { color, Palette.Accent, new Rgba(255, 255, 255) };
                        _particles.Add(new EffectParticle
                        {
                            X = bx + (float)_rng.NextDouble() * TetrisBoard.Width * tile, Y = y + (float)(_rng.NextDouble() - 0.5) * tile * 0.6f,
                            VX = -150f + (float)_rng.NextDouble() * 300f, VY = -70f - (float)_rng.NextDouble() * 140f,
                            Life = 0.36f + (float)_rng.NextDouble() * 0.3f, MaxLife = 0.66f, Size = 2.5f + (float)_rng.NextDouble() * 4f,
                            Color = cols[(int)(_rng.NextDouble() * cols.Length) % cols.Length]
                        });
                    }
                }
            }
            float fx = bx + TetrisBoard.Width * tile * 0.5f;
            float fy = firstVisibleRow >= 0 ? by + (firstVisibleRow - TetrisBoard.HiddenRows + 0.2f) * tile : by + 70f;
            AddFloating(fx, fy, "+" + e.Points.ToString("N0"), color, e.Lines >= 4 ? 1.15f : 0.94f, 1.05f, 0f, -34f);
            _boardShake = Math.Max(_boardShake, 2.5f + e.Lines * 1.7f + (e.Lines >= 4 ? 4.5f : 0f));
            _flash = Math.Max(_flash, e.Lines >= 4 ? 0.55f : 0.16f + e.Lines * 0.03f);
        }

        /// <summary>
        /// Handles the t spin no line using the specified e
        /// </summary>
        /// <param name="e">The </param>
        private void HandleTSpinNoLine(GameEvent e)
        {
            Sfx("Audio/sfx_tspin.wav", 0.86f);
            Rgba color = Palette.AccentSoft;
            ShowBanner(e.TSpin == TSpinKind.Mini ? "T-SPIN MINI" : "T-SPIN", "+" + e.Points.ToString("N0") + " PTS", color, 1.05f, 1.12f);
            BoardMetrics(out float bx, out float by, out float tile);
            float cx = bx + TetrisBoard.Width * tile * 0.5f;
            float cy = by + TetrisBoard.VisibleHeight * tile * 0.42f;
            AddFloating(cx, cy, "+" + e.Points.ToString("N0"), color, 0.98f, 1.05f, 0f, -34f);
            SpawnBurst(cx, cy, new[] { color, Palette.Accent, new Rgba(255, 255, 255) }, 22, 70f, 220f);
            _boardShake = Math.Max(_boardShake, 5f);
            _flash = Math.Max(_flash, 0.2f);
        }

        /// <summary>
        /// Handles the perfect clear using the specified e
        /// </summary>
        /// <param name="e">The </param>
        private void HandlePerfectClear(GameEvent e)
        {
            BoardMetrics(out float bx, out float by, out float tile);
            float cx = bx + TetrisBoard.Width * tile * 0.5f;
            float cy = by + TetrisBoard.VisibleHeight * tile * 0.36f;
            ShowBanner("PERFECT CLEAR!", "+" + e.Points.ToString("N0") + " BONUS", Palette.Accent, 1.45f, 1.3f);
            Sfx("Audio/sfx_complete.wav", 0.88f);
            AddFloating(cx, cy + 34f, "PERFECT CLEAR", Palette.Accent, 1.0f, 1.1f, 0f, -26f);
            SpawnBurst(cx, cy, new[] { Palette.Accent, Palette.AccentSoft, new Rgba(255, 255, 255), new Rgba(255, 156, 220) }, 42, 80f, 300f);
            _flash = Math.Max(_flash, 0.65f);
            _boardShake = Math.Max(_boardShake, 7f);
        }

        /// <summary>
        /// Spawns the tetris sparkles using the specified e
        /// </summary>
        /// <param name="e">The </param>
        private void SpawnTetrisSparkles(GameEvent e)
        {
            BoardMetrics(out float bx, out float by, out float tile);
            for (int i = 0; i < 20; i++)
            {
                Rgba[] cols = { Palette.Accent, Palette.AccentSoft, new Rgba(255, 255, 255) };
                _particles.Add(new EffectParticle
                {
                    X = bx + (float)_rng.NextDouble() * TetrisBoard.Width * tile,
                    Y = by + (float)_rng.NextDouble() * TetrisBoard.VisibleHeight * tile,
                    VX = -110f + (float)_rng.NextDouble() * 220f, VY = -110f - (float)_rng.NextDouble() * 130f,
                    Life = 0.5f + (float)_rng.NextDouble() * 0.4f, MaxLife = 0.9f, Size = 2f + (float)_rng.NextDouble() * 4f,
                    Color = cols[i % cols.Length]
                });
            }
        }

        /// <summary>
        /// Lines the name using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <returns>The string</returns>
        private static string LineName(int lines)
        {
            switch (lines)
            {
                case 1: return "SINGLE";
                case 2: return "DOUBLE";
                case 3: return "TRIPLE";
                case 4: return "TETRIS";
                default: return lines + " LINES";
            }
        }

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void GoToScreen(TetrisScreen screen)
        {
            if (screen != TetrisScreen.Game)
            {
                _game = null;
                _paused = false;
                _handledResult = false;
                _lastResult = null;
                _lastNewHighScore = false;
                _newAchievementsThisRun.Clear();
                ClearEffects();
            }
            if (screen == TetrisScreen.Settings) { _rebindAction = -1; _sliderId = 0; }
            _screen = screen;
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        /// <summary>
        /// Applies the settings to options using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="mode">The mode</param>
        private void ApplySettingsToOptions(TetrisGameOptions options, GameMode mode)
        {
            if (options == null) return;
            TetrisSettings s = _config.Settings;
            options.DasSeconds = s.DasSeconds;
            options.ArrSeconds = s.ArrSeconds;
            options.NextCount = s.NextCount;
            options.GhostOpacity = s.GhostOpacity;
            options.GhostEnabled = options.GhostEnabled && s.GhostEnabled;
            if (mode == GameMode.Master) options.LockDelay = Math.Min(options.LockDelay, s.LockDelay);
            else options.LockDelay = s.LockDelay;
            if (options.Challenge != null) options.Challenge = options.Challenge.Clone();
        }

        /// <summary>
        /// Starts the mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        private void StartMode(GameMode mode)
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(mode, _config.Settings.DefaultStartLevel);
            ApplySettingsToOptions(options, mode);
            StartGame(options, "Audio/sfx_complete.wav");
        }

        /// <summary>
        /// Starts the challenge using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
        private void StartChallenge(TetrisChallengeDefinition definition)
        {
            if (definition == null) return;
            TetrisGameOptions options = definition.CreateOptions();
            ApplySettingsToOptions(options, GameMode.Challenge);
            StartGame(options, "Audio/sfx_complete.wav");
        }

        /// <summary>
        /// Builds the custom options
        /// </summary>
        /// <returns>The options</returns>
        private TetrisGameOptions BuildCustomOptions()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Custom, _customStartLevel);
            options.StartLevel = Math.Max(1, Math.Min(15, _customStartLevel));
            options.GravityScale = 1.0 / CustomGravitySpeeds[Math.Max(0, Math.Min(CustomGravitySpeeds.Length - 1, _customGravityIndex))];
            options.LinesPerLevel = CustomLinesPerLevelOptions[Math.Max(0, Math.Min(CustomLinesPerLevelOptions.Length - 1, _customLplIndex))];
            options.GoalLines = Math.Max(0, _customGoalLines);
            options.TimeLimitSeconds = Math.Max(0, _customTimeLimit);
            options.LevelProgression = true;
            options.HoldEnabled = _customHold;
            options.GhostEnabled = _customGhost;
            options.Scoring = _customModernScoring ? ScoringStyle.Modern : ScoringStyle.Classic;
            options.Rotation = _customSrs ? RotationRule.SRS : RotationRule.Simple;
            return options;
        }

        /// <summary>
        /// Starts the custom game
        /// </summary>
        private void StartCustomGame()
        {
            TetrisGameOptions options = BuildCustomOptions();
            ApplySettingsToOptions(options, GameMode.Custom);
            StartGame(options, "Audio/sfx_complete.wav");
        }

        /// <summary>
        /// Starts the game using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="startSound">The start sound</param>
        private void StartGame(TetrisGameOptions options, string startSound = null)
        {
            _game = TetrisGame.Create(options);
            _screen = TetrisScreen.Game;
            _paused = false;
            _handledResult = false;
            _lastResult = null;
            _lastNewHighScore = false;
            _newAchievementsThisRun.Clear();
            _sliderId = 0;
            ClearEffects();
            _screenFade = 0.85f;
            if (!string.IsNullOrEmpty(startSound)) Sfx(startSound, 0.55f);
            UpdateMusicTrack();
        }

        /// <summary>
        /// Handles the result
        /// </summary>
        private void HandleResult()
        {
            if (_game == null || !_game.GameEnded || _handledResult) return;
            _handledResult = true;
            _lastResult = _config.RecordFinished(_game);
            _lastNewHighScore = _config.LastRunNewHighScore;
            _newAchievementsThisRun.Clear();
            foreach (string id in _config.LastRunNewAchievements) _newAchievementsThisRun.Add(id);
            _resultDelay = 0.6f;
            _resultReveal = 0f;
        }

        /// <summary>
        /// Toggles the pause
        /// </summary>
        private void TogglePause()
        {
            if (_game == null || _game.GameEnded) return;
            _paused = !_paused;
            _game.Paused = _paused;
            _sliderId = 0;
            Sfx("Audio/sfx_button.wav", 0.55f);
        }

        /// <summary>
        /// Resumes the game
        /// </summary>
        private void ResumeGame()
        {
            if (_game == null) return;
            _paused = false;
            _game.Paused = false;
            Sfx("Audio/sfx_button.wav", 0.55f);
        }

        /// <summary>
        /// Restarts the current
        /// </summary>
        private void RestartCurrent()
        {
            if (_game == null) return;
            if (_game.GameEnded && !_handledResult) HandleResult();
            if (!_game.GameEnded)
            {
                _game.Abandon();
                _config.RecordFinished(_game);
            }
            _game.Restart();
            _paused = false;
            _handledResult = false;
            _lastResult = null;
            _lastNewHighScore = false;
            _newAchievementsThisRun.Clear();
            ClearEffects();
            _screenFade = 0.7f;
            Sfx("Audio/sfx_button.wav", 0.55f);
            UpdateMusicTrack();
        }

        /// <summary>
        /// Leaves the game to menu
        /// </summary>
        private void LeaveGameToMenu()
        {
            if (_game != null)
            {
                if (!_game.GameEnded)
                {
                    _game.Abandon();
                    _config.RecordFinished(_game);
                }
                else if (!_handledResult) HandleResult();
            }
            GoToScreen(TetrisScreen.MainMenu);
        }

        /// <summary>
        /// Toggles the quick setting using the specified setting
        /// </summary>
        /// <param name="setting">The setting</param>
        private void ToggleQuickSetting(string setting)
        {
            TetrisSettings s = _config.Settings;
            switch (setting)
            {
                case "ghost": s.GhostEnabled = !s.GhostEnabled; if (_game != null) _game.Options.GhostEnabled = s.GhostEnabled; break;
                case "music": s.MusicEnabled = !s.MusicEnabled; break;
                case "sfx": s.SfxEnabled = !s.SfxEnabled; break;
                case "grid": s.ShowGrid = !s.ShowGrid; break;
            }
            _config.Save();
            Sfx("Audio/sfx_button.wav", 0.5f);
        }

        /// <summary>
        /// Cycles the theme
        /// </summary>
        private void CycleTheme()
        {
            TetrisSettings s = _config.Settings;
            s.Theme = (VisualTheme)(((int)s.Theme + 1) % 6);
            _config.Save();
            Sfx("Audio/sfx_button.wav", 0.5f);
        }

        /// <summary>
        /// Restores the default settings
        /// </summary>
        private void RestoreDefaultSettings()
        {
            _config.Data.Settings = new TetrisSettings();
            _config.Save();
            _rebindAction = -1;
            _sliderId = 0;
            Toast("Default settings restored.");
        }

        /// <summary>
        /// Applies the captured key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void ApplyCapturedKey(ConsoleKey key)
        {
            if (_rebindAction < 0) return;
            TetrisAction action = (TetrisAction)_rebindAction;
            if (key == ConsoleKey.Escape)
            {
                _rebindAction = -1;
                Toast("Key rebind cancelled.");
                return;
            }
            TetrisSettings s = _config.Settings;
            ConsoleKey old = s.GetKey(action);
            for (int i = 0; i < (int)TetrisAction.Count; i++)
            {
                TetrisAction other = (TetrisAction)i;
                if (other != action && s.GetKey(other) == key) s.SetKey(other, old);
            }
            s.SetKey(action, key);
            _rebindAction = -1;
            _config.Save();
            Toast(ActionName(action) + " bound to " + KeyLabel(key) + ".");
        }


        /// <summary>
        /// Actions the name using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        /// <returns>The string</returns>
        private static string ActionName(TetrisAction action)
        {
            switch (action)
            {
                case TetrisAction.Left: return "MOVE LEFT";
                case TetrisAction.Right: return "MOVE RIGHT";
                case TetrisAction.SoftDrop: return "SOFT DROP";
                case TetrisAction.RotateClockwise: return "ROTATE CW";
                case TetrisAction.RotateCounterClockwise: return "ROTATE CCW";
                case TetrisAction.HardDrop: return "HARD DROP";
                case TetrisAction.Hold: return "HOLD";
                default: return "PAUSE";
            }
        }

        /// <summary>
        /// Keys the label using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The string</returns>
        private static string KeyLabel(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.LeftArrow: return "LEFT";
                case ConsoleKey.RightArrow: return "RIGHT";
                case ConsoleKey.UpArrow: return "UP";
                case ConsoleKey.DownArrow: return "DOWN";
                case ConsoleKey.Spacebar: return "SPACE";
                case ConsoleKey.Escape: return "ESC";
                case ConsoleKey.Enter: return "ENTER";
                case ConsoleKey.Backspace: return "BACKSPACE";
                case ConsoleKey.Tab: return "TAB";
                case ConsoleKey.LeftWindows: return "LWIN";
                case ConsoleKey.RightWindows: return "RWIN";
                case ConsoleKey.Delete: return "DELETE";
                case ConsoleKey.Insert: return "INSERT";
                case ConsoleKey.Home: return "HOME";
                case ConsoleKey.End: return "END";
                case ConsoleKey.PageUp: return "PGUP";
                case ConsoleKey.PageDown: return "PGDN";
                default: return key.ToString().ToUpperInvariant();
            }
        }

        /// <summary>
        /// Ups the arrow available for clockwise
        /// </summary>
        /// <returns>The bool</returns>
        private bool UpArrowAvailableForClockwise()
        {
            TetrisSettings s = _config.Settings;
            for (int i = 0; i < (int)TetrisAction.Count; i++)
                if (s.GetKey((TetrisAction)i) == ConsoleKey.UpArrow) return false;
            return true;
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (_screen != TetrisScreen.Game || _game == null || _paused || _game.State != TetrisGameState.Playing) return;
            TetrisSettings s = _config.Settings;
            // The engine releases held inputs when a piece locks, so a physically held key is re-applied to the new piece.
            if (key == s.GetKey(TetrisAction.SoftDrop))
            {
                if (_softDropHeldPhysical && !_game.SoftDropHeld) _game.SetSoftDrop(true);
            }
            else if (key == s.GetKey(TetrisAction.Left))
            {
                if (_leftHeld && _game.HeldDirection == 0) _game.PressLeft();
            }
            else if (key == s.GetKey(TetrisAction.Right))
            {
                if (_rightHeld && _game.HeldDirection == 0) _game.PressRight();
            }
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            if (_screen != TetrisScreen.Game || _game == null) return;
            TetrisSettings s = _config.Settings;
            if (key == s.GetKey(TetrisAction.SoftDrop))
            {
                _softDropHeldPhysical = false;
                _game.SetSoftDrop(false);
            }
            else if (key == s.GetKey(TetrisAction.Left))
            {
                _leftHeld = false;
                _game.ReleaseLeft();
            }
            else if (key == s.GetKey(TetrisAction.Right))
            {
                _rightHeld = false;
                _game.ReleaseRight();
            }
        }

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (_rebindAction >= 0)
            {
                ApplyCapturedKey(key);
                return;
            }
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            if (_screen == TetrisScreen.Game) { HandleGameKey(key); return; }
            if (key != ConsoleKey.Escape) return;
            if (_screen == TetrisScreen.MainMenu) Context?.Exit();
            else
            {
                if (_screen == TetrisScreen.Settings) _config.Save();
                GoToScreen(TetrisScreen.MainMenu);
            }
        }

        /// <summary>
        /// Handles the game key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleGameKey(ConsoleKey key)
        {
            if (_game == null) return;
            TetrisSettings s = _config.Settings;
            if (_game.GameEnded)
            {
                if (_resultDelay > 0f) return;
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) RestartCurrent();
                else if (key == ConsoleKey.Escape)
                {
                    if (!_handledResult) HandleResult();
                    GoToScreen(TetrisScreen.MainMenu);
                }
                return;
            }
            if (_paused)
            {
                if (key == s.GetKey(TetrisAction.Pause) || key == ConsoleKey.Escape) ResumeGame();
                else if (key == ConsoleKey.R) RestartCurrent();
                else if (key == ConsoleKey.M) LeaveGameToMenu();
                return;
            }
            if (key == s.GetKey(TetrisAction.Pause)) { TogglePause(); return; }
            if (_game.State != TetrisGameState.Playing) return;
            if (key == s.GetKey(TetrisAction.Left)) { _leftHeld = true; _game.PressLeft(); return; }
            if (key == s.GetKey(TetrisAction.Right)) { _rightHeld = true; _game.PressRight(); return; }
            if (key == s.GetKey(TetrisAction.SoftDrop)) { _softDropHeldPhysical = true; _game.SetSoftDrop(true); return; }
            if (key == s.GetKey(TetrisAction.RotateClockwise) || (key == ConsoleKey.UpArrow && UpArrowAvailableForClockwise())) { _game.RotateClockwise(); return; }
            if (key == s.GetKey(TetrisAction.RotateCounterClockwise)) { _game.RotateCounterClockwise(); return; }
            if (key == s.GetKey(TetrisAction.HardDrop))
            {
                ActivePiece piece = _game.Current;
                if (piece != null)
                {
                    _pendingDropType = piece.Type;
                    _pendingDropRotation = piece.Rotation;
                    _pendingDropX = piece.X;
                    _pendingDropY = piece.Y;
                    _pendingDropGhostY = _game.GhostY;
                    _pendingDropValid = true;
                }
                _game.HardDrop();
                return;
            }
            if (key == s.GetKey(TetrisAction.Hold)) { _game.Hold(); return; }
        }
    }
}
