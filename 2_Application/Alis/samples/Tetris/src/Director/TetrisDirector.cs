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
    public enum TetrisScreen { MainMenu, GameModes, Challenges, CustomSetup, HighScores, Statistics, Achievements, Settings, Game }
    public enum SettingsTab { Gameplay, Visuals, Audio, Controls }

    internal sealed class FloatingText
    {
        public float X, Y, VX, VY;
        public string Text = string.Empty;
        public float Life, MaxLife, Scale;
        public Rgba Color;
    }

    internal sealed class EffectParticle
    {
        public float X, Y, VX, VY;
        public float Life, MaxLife, Size;
        public Rgba Color;
    }

    internal sealed class LineFlash
    {
        public int Row;
        public float Life, MaxLife;
        public Rgba Color;
    }

    internal sealed class DropTrail
    {
        public float X, YStart, YEnd;
        public float Life, MaxLife;
        public Rgba Color;
    }

    public sealed partial class TetrisDirector : ImmediateModeGame
    {
        public const float DesignW = 1280f;
        public const float DesignH = 720f;
        private const float TopBarHeight = 52f;

        private static readonly double[] CustomGravitySpeeds = { 0.5, 0.75, 1.0, 1.25, 1.5, 2.0 };
        private static readonly int[] CustomLinesPerLevelOptions = { 5, 10, 15, 20 };
        private static readonly int[] CustomColorCycle =
        {
            -1, 0x22D4FC, 0xFAD02E, 0xAA58F6, 0x46D66E, 0xF4424E, 0x3A70F6, 0xFC8C2A, 0xFFFFFF, 0x7A8498
        };

        private readonly GameConfiguration _config = new GameConfiguration();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameEvent> _eventBuffer = new List<GameEvent>();
        private readonly List<FloatingText> _floating = new List<FloatingText>();
        private readonly List<EffectParticle> _particles = new List<EffectParticle>();
        private readonly List<LineFlash> _lineFlashes = new List<LineFlash>();
        private readonly List<DropTrail> _dropTrails = new List<DropTrail>();
        private readonly List<string> _newAchievementsThisRun = new List<string>();
        private readonly Random _rng = new Random(2026);

        private TetrisScreen _screen = TetrisScreen.MainMenu;
        private SettingsTab _settingsTab = SettingsTab.Gameplay;
        private TetrisGame _game;
        private bool _paused;
        private bool _handledResult;
        private TetrisRunResult _lastResult;
        private bool _lastNewHighScore;
        private bool _blockUiInput;
        private bool _leftHeld, _rightHeld, _softDropHeldPhysical;
        private int _scoreFilter = -1;
        private int _statsFilter = -1;

        private float _time;
        private float _screenFade;
        private float _toastTimer;
        private string _toastText = string.Empty;
        private float _flash;
        private float _boardShake;
        private float _resultDelay;
        private float _resultReveal;
        private float _holdFlash;
        private float _nextFlash;
        private string _bannerTitle = string.Empty;
        private string _bannerSub = string.Empty;
        private float _bannerTimer, _bannerMax;
        private Rgba _bannerColor;
        private float _bannerScale = 1f;

        private float _mouseX, _mouseY;
        private bool _mouseValid;
        private bool _leftPressed, _leftDown;
        private int _sliderId;
        private float _sliderX, _sliderW;
        private double _sliderMin, _sliderMax;

        private int _rebindAction = -1;

        private int _customStartLevel = 1;
        private int _customGravityIndex = 2;
        private int _customGoalLines;
        private int _customTimeLimit;
        private int _customLplIndex = 1;
        private bool _customHold = true;
        private bool _customGhost = true;
        private bool _customModernScoring = true;
        private bool _customSrs = true;

        private TetrominoType _prevType = TetrominoType.T;
        private RotationState _prevRotation = RotationState.Spawn;
        private int _prevX, _prevY, _prevGhostY;
        private TetrominoType _pendingDropType = TetrominoType.T;
        private RotationState _pendingDropRotation = RotationState.Spawn;
        private int _pendingDropX, _pendingDropY, _pendingDropGhostY;
        private bool _pendingDropValid;

        private AudioSource _music;
        private bool _musicReady;
        private string _musicTrack = string.Empty;
        private float _lastMusicVolume = -1f;

        public GameConfiguration Configuration => _config;
        public TetrisGame Game => _game;
        public TetrisScreen Screen => _screen;
        public SettingsTab CurrentSettingsTab => _settingsTab;
        protected override float DesignWidth => DesignW;
        protected override float DesignHeight => DesignH;

        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            UpdateMusicTrack();
        }

        protected override void OnGameExit()
        {
            try { _config.Save(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        private void Toast(string text)
        {
            _toastText = text ?? string.Empty;
            _toastTimer = 2.4f;
        }

        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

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

        private void ShowBanner(string title, string subtitle, Rgba color, float seconds, float scale)
        {
            _bannerTitle = title ?? string.Empty;
            _bannerSub = subtitle ?? string.Empty;
            _bannerColor = color;
            _bannerTimer = seconds;
            _bannerMax = seconds;
            _bannerScale = scale;
        }

        private void AddFloating(float x, float y, string text, Rgba color, float scale = 0.9f, float life = 1.0f, float vx = 0f, float vy = -34f)
        {
            _floating.Add(new FloatingText
            {
                X = x, Y = y, VX = vx, VY = vy, Text = text ?? string.Empty,
                Life = life, MaxLife = life, Color = color, Scale = scale
            });
        }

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

        private void StartMode(GameMode mode)
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(mode, _config.Settings.DefaultStartLevel);
            ApplySettingsToOptions(options, mode);
            StartGame(options, "Audio/sfx_complete.wav");
        }

        private void StartChallenge(TetrisChallengeDefinition definition)
        {
            if (definition == null) return;
            TetrisGameOptions options = definition.CreateOptions();
            ApplySettingsToOptions(options, GameMode.Challenge);
            StartGame(options, "Audio/sfx_complete.wav");
        }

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

        private void StartCustomGame()
        {
            TetrisGameOptions options = BuildCustomOptions();
            ApplySettingsToOptions(options, GameMode.Custom);
            StartGame(options, "Audio/sfx_complete.wav");
        }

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

        private void TogglePause()
        {
            if (_game == null || _game.GameEnded) return;
            _paused = !_paused;
            _game.Paused = _paused;
            _sliderId = 0;
            Sfx("Audio/sfx_button.wav", 0.55f);
        }

        private void ResumeGame()
        {
            if (_game == null) return;
            _paused = false;
            _game.Paused = false;
            Sfx("Audio/sfx_button.wav", 0.55f);
        }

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

        private void CycleTheme()
        {
            TetrisSettings s = _config.Settings;
            s.Theme = (VisualTheme)(((int)s.Theme + 1) % 6);
            _config.Save();
            Sfx("Audio/sfx_button.wav", 0.5f);
        }

        private void RestoreDefaultSettings()
        {
            _config.Data.Settings = new TetrisSettings();
            _config.Save();
            _rebindAction = -1;
            _sliderId = 0;
            Toast("Default settings restored.");
        }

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

        private bool UpArrowAvailableForClockwise()
        {
            TetrisSettings s = _config.Settings;
            for (int i = 0; i < (int)TetrisAction.Count; i++)
                if (s.GetKey((TetrisAction)i) == ConsoleKey.UpArrow) return false;
            return true;
        }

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
