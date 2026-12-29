// --------------------------------------------------------------------------
//  File:PacManDirector.cs
//  Alis: PAC-MAN THE MAZE MASTER - ALIS ImmediateModeGame director: lifecycle, input, audio and session flow
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.PacMan
{
    public enum PacManScreen { MainMenu, GameModes, GhostChallenges, CustomMaze, HighScores, Instructions, Settings, Game }

    internal sealed class FloatingText
    {
        public float TileX, TileY;
        public string Text = string.Empty;
        public float Life, MaxLife;
        public Rgba Color;
    }

    internal sealed class EffectParticle
    {
        public float X, Y, VX, VY;
        public float Life, MaxLife, Size;
        public Rgba Color;
    }

    public sealed partial class PacManDirector : ImmediateModeGame
    {
        public const float MazeX = 360f;
        public const float MazeY = 76f;
        public const float Tile = 20f;
        public const float MazePixelWidth = MazeGrid.Width * Tile;
        public const float MazePixelHeight = MazeGrid.Height * Tile;
        public const float LeftPanelX = 24f;
        public const float RightPanelX = 940f;
        public const float SidePanelY = 76f;
        public const float SidePanelWidth = 316f;
        public const float SidePanelHeight = 600f;

        private readonly GameConfiguration _config = new GameConfiguration();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameEvent> _eventBuffer = new List<GameEvent>();
        private readonly List<FloatingText> _floating = new List<FloatingText>();
        private readonly List<EffectParticle> _particles = new List<EffectParticle>();
        private readonly Random _rng = new Random(1980);

        private static readonly UiWidgetTheme Theme = new UiWidgetTheme
        {
            Shape = UiWidgetShape.CutCorner,
            PanelFill = new Color(4, 8, 24, 246),
            PanelRaised = new Color(9, 15, 42, 248),
            Border = new Color(38, 66, 168, 255),
            BorderBright = new Color(64, 148, 255, 255),
            Accent = new Color(255, 226, 42, 255),
            AccentSoft = new Color(86, 196, 255, 255),
            ButtonFill = new Color(10, 18, 52, 248),
            ButtonHover = new Color(20, 36, 96, 250),
            ButtonSelected = new Color(42, 48, 120, 252),
            ButtonDisabled = new Color(7, 9, 22, 228),
            Text = new Color(238, 240, 252, 255),
            MutedText = new Color(140, 154, 198, 255),
            SelectedText = new Color(255, 242, 160, 255),
            Track = new Color(2, 3, 10, 255),
            Positive = new Color(102, 232, 158, 255),
            Negative = new Color(255, 82, 102, 255)
        };

        private static readonly Rgba Yellow = new Rgba(255, 226, 42);
        private static readonly Rgba Cyan = new Rgba(86, 206, 255);
        private static readonly Rgba Pink = new Rgba(255, 156, 220);
        private static readonly Rgba Red = new Rgba(255, 64, 74);
        private static readonly Rgba Orange = new Rgba(255, 164, 54);
        private static readonly Rgba Blue = new Rgba(62, 108, 255);

        private PacManScreen _screen = PacManScreen.MainMenu;
        private PacManGame _game;
        private bool _paused;
        private bool _handledResult;
        private PacManRunResult _lastResult;
        private bool _lastNewHighScore;
        private bool _blockUiInput;

        private float _time;
        private float _screenFade;
        private float _toastTimer;
        private string _toastText = string.Empty;
        private float _flash;
        private bool _chompToggle;

        private float _mouseX, _mouseY;
        private bool _mouseValid;
        private bool _leftPressed, _leftDown;
        private int _volumeDrag;
        private float _volumeX, _volumeW;

        private MazeVariant _customVariant = MazeVariant.Classic;
        private DifficultyPreset _customDifficulty = DifficultyPreset.Normal;
        private int _customLives = 3;
        private int _customStartingLevel = 1;

        private AudioSource _music;
        private bool _musicReady;
        private string _musicTrack = string.Empty;
        private float _lastMusicVolume = -1f;
        private MazeGrid _demoMaze;

        public GameConfiguration Configuration => _config;
        public PacManGame Game => _game;
        public PacManScreen Screen => _screen;
        protected override float DesignWidth => 1280f;
        protected override float DesignHeight => 720f;

        protected override void OnGameStart()
        {
            _demoMaze = new MazeGrid(MazeVariant.Classic);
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

        private static Color ToColor(Rgba c, int alpha = 255) => new Color(c.R, c.G, c.B, alpha);
        private static Color BlueLine => new Color(54, 104, 255, 255);
        private static Color MazeFill => new Color(5, 10, 48, 255);

        private void Toast(string text)
        {
            _toastText = text ?? string.Empty;
            _toastTimer = 2.6f;
        }

        private void Sfx(string file, float scale = 1f, bool interaction = false)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            if (interaction && !_config.Settings.SfxEnabled) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        private void UpdateMusicTrack()
        {
            string wanted = _screen == PacManScreen.Game ? "Audio/music_game.wav" : "Audio/music_intro.wav";
            float factor = _screen == PacManScreen.Game ? 0.25f : 0.38f;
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
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 4.2f);
            if (_toastTimer > 0f) _toastTimer = Math.Max(0f, _toastTimer - deltaTime);
            if (_flash > 0f) _flash = Math.Max(0f, _flash - deltaTime * 2.6f);
            ReadPointer();
            UpdateVolumeDrag();
            if (_screen == PacManScreen.Game && _game != null && !_paused)
            {
                _game.Update(deltaTime);
                ProcessGameEvents();
                UpdateEffects(deltaTime);
                if (_game.GameEnded && !_handledResult) HandleResult();
            }
            UpdateMusicTrack();
        }

        private void UpdateVolumeDrag()
        {
            if (_volumeDrag == 0) return;
            if (!_leftDown)
            {
                _volumeDrag = 0;
                _config.Save();
                return;
            }
            float value = Math.Max(0f, Math.Min(1f, (_mouseX - _volumeX) / Math.Max(1f, _volumeW))) * 100f;
            if (_volumeDrag == 1) _config.Settings.MusicVolume = (int)Math.Round(value);
            else _config.Settings.SfxVolume = (int)Math.Round(value);
        }

        private void ProcessGameEvents()
        {
            if (_game == null) return;
            _eventBuffer.Clear();
            _game.DrainEvents(_eventBuffer);
            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                GameEvent e = _eventBuffer[i];
                switch (e.Type)
                {
                    case GameEventType.PelletEaten:
                        _chompToggle = !_chompToggle;
                        Sfx(_chompToggle ? "Audio/sfx_chomp1.wav" : "Audio/sfx_chomp2.wav", 0.5f);
                        break;
                    case GameEventType.PowerPelletEaten:
                        Sfx("Audio/sfx_power.wav", 0.8f);
                        break;
                    case GameEventType.GhostEaten:
                        Sfx("Audio/sfx_ghost_eaten.wav", 0.85f);
                        AddFloating(e.TileX, e.TileY, e.Points.ToString(), Yellow);
                        SpawnBurst(e.TileX, e.TileY, new[] { Cyan, Yellow, Pink }, 16);
                        break;
                    case GameEventType.FruitEaten:
                        Sfx("Audio/sfx_fruit.wav", 0.85f);
                        AddFloating(e.TileX, e.TileY, e.Points.ToString(), Pink);
                        SpawnBurst(e.TileX, e.TileY, new[] { Yellow, Orange, Pink }, 14);
                        break;
                    case GameEventType.FruitExpired:
                        break;
                    case GameEventType.ExtraLife:
                        Sfx("Audio/sfx_extra_life.wav", 0.85f);
                        Toast("EXTRA LIFE!");
                        break;
                    case GameEventType.Death:
                        Sfx("Audio/sfx_death.wav", 0.9f);
                        _flash = 0.6f;
                        SpawnBurst(e.TileX, e.TileY, new[] { Yellow, Red, Cyan }, 26);
                        break;
                    case GameEventType.LevelStart:
                        Sfx("Audio/sfx_level_start.wav", 0.65f);
                        break;
                    case GameEventType.LevelComplete:
                        Sfx("Audio/sfx_level_complete.wav", 0.85f);
                        break;
                    case GameEventType.GameOver:
                        Sfx("Audio/sfx_game_over.wav", 0.85f);
                        break;
                    case GameEventType.ChallengeWon:
                        Sfx("Audio/sfx_level_complete.wav", 0.9f);
                        SpawnBurst(_game.PacMan.X, _game.PacMan.Y, new[] { Yellow, Cyan, Pink }, 24);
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
                if (ft.Life <= 0f) _floating.RemoveAt(i);
            }
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                EffectParticle p = _particles[i];
                p.Life -= deltaTime;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.X += p.VX * deltaTime; p.Y += p.VY * deltaTime; p.VY += 36f * deltaTime;
            }
        }

        private void AddFloating(float tileX, float tileY, string text, Rgba color)
        {
            _floating.Add(new FloatingText { TileX = tileX, TileY = tileY, Text = text, Life = 1.1f, MaxLife = 1.1f, Color = color });
        }

        private void SpawnBurst(float tileX, float tileY, Rgba[] colors, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                float speed = 22f + (float)_rng.NextDouble() * 58f;
                float life = 0.35f + (float)_rng.NextDouble() * 0.45f;
                _particles.Add(new EffectParticle
                {
                    X = MazeX + (tileX + 0.5f) * Tile, Y = MazeY + (tileY + 0.5f) * Tile,
                    VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed,
                    Life = life, MaxLife = life, Size = 2f + (float)_rng.NextDouble() * 4f,
                    Color = colors[i % colors.Length]
                });
            }
        }

        private void ClearEffects()
        {
            _floating.Clear();
            _particles.Clear();
            _flash = 0f;
        }

        private void GoToScreen(PacManScreen screen)
        {
            if (screen != PacManScreen.Game) { _game = null; _paused = false; _handledResult = false; ClearEffects(); }
            _screen = screen;
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        private void StartMode(GameMode mode)
        {
            PacManGameOptions options = new PacManGameOptions
            {
                Mode = mode, Variant = MazeVariant.Classic, Difficulty = DifficultyPreset.Normal,
                StartingLives = 3, StartingLevel = 1, ReadyDelay = 1.6, EnableGhosts = true
            };
            if (mode == GameMode.TimeAttack) options.TimeAttackSeconds = 120;
            StartGame(options);
        }

        private void StartChallenge(GhostChallengeDefinition definition)
        {
            PacManGameOptions options = new PacManGameOptions
            {
                Mode = GameMode.GhostChallenge, Challenge = definition.Clone(), Variant = MazeVariant.Classic,
                Difficulty = DifficultyPreset.Normal, ReadyDelay = 1.6, EnableGhosts = true
            };
            StartGame(options);
        }

        private void StartCustomGame()
        {
            PacManGameOptions options = new PacManGameOptions
            {
                Mode = GameMode.CustomMaze, Variant = _customVariant, Difficulty = _customDifficulty,
                StartingLives = _customLives, StartingLevel = _customStartingLevel, ReadyDelay = 1.6, EnableGhosts = true
            };
            StartGame(options);
        }

        private void StartGame(PacManGameOptions options)
        {
            _game = PacManGame.Create(options);
            _screen = PacManScreen.Game;
            _paused = false;
            _handledResult = false;
            _lastResult = null;
            _lastNewHighScore = false;
            ClearEffects();
            _screenFade = 1f;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
            UpdateMusicTrack();
        }

        private void HandleResult()
        {
            if (_game == null || !_game.GameEnded || _handledResult) return;
            _handledResult = true;
            _lastResult = _config.RecordFinished(_game);
            _lastNewHighScore = _config.LastRunNewHighScore;
        }

        private void TogglePause()
        {
            if (_game == null || _game.GameEnded) return;
            _paused = !_paused;
            _game.Paused = _paused;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
        }

        private void ResumeGame()
        {
            if (_game == null) return;
            _paused = false;
            _game.Paused = false;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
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
            ClearEffects();
            _screenFade = 1f;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
        }

        private void LeaveGameToMenu()
        {
            if (_game != null && !_game.GameEnded)
            {
                _game.Abandon();
                _config.RecordFinished(_game);
            }
            GoToScreen(PacManScreen.MainMenu);
        }

        protected override void OnGameKeyHeld(ConsoleKey key) { }
        protected override void OnGameKeyReleased(ConsoleKey key) { }

        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            if (_screen == PacManScreen.Game) { HandleGameKey(key); return; }
            if (key != ConsoleKey.Escape) return;
            if (_screen == PacManScreen.MainMenu) Context?.Exit();
            else
            {
                if (_screen == PacManScreen.Settings) _config.Save();
                GoToScreen(PacManScreen.MainMenu);
            }
        }

        private void HandleGameKey(ConsoleKey key)
        {
            if (_game == null) return;
            if (_game.State == GameState.GameOver || _game.State == GameState.ChallengeWon)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) RestartCurrent();
                else if (key == ConsoleKey.Escape)
                {
                    if (!_handledResult) HandleResult();
                    GoToScreen(PacManScreen.MainMenu);
                }
                return;
            }
            if (_paused)
            {
                if (key == ConsoleKey.Escape) ResumeGame();
                else if (key == ConsoleKey.R) RestartCurrent();
                else if (key == ConsoleKey.M) LeaveGameToMenu();
                return;
            }
            if (key == ConsoleKey.Escape) { TogglePause(); return; }
            if (_game.State != GameState.Ready && _game.State != GameState.Playing) return;
            Direction dir = Direction.None;
            if (key == ConsoleKey.UpArrow) dir = Direction.Up;
            else if (key == ConsoleKey.DownArrow) dir = Direction.Down;
            else if (key == ConsoleKey.LeftArrow) dir = Direction.Left;
            else if (key == ConsoleKey.RightArrow) dir = Direction.Right;
            else if (_config.Settings.AlternativeControls)
            {
                if (key == ConsoleKey.W) dir = Direction.Up;
                else if (key == ConsoleKey.S) dir = Direction.Down;
                else if (key == ConsoleKey.A) dir = Direction.Left;
                else if (key == ConsoleKey.D) dir = Direction.Right;
            }
            if (dir != Direction.None) _game.PacMan.RequestDirection(dir);
        }
    }
}
