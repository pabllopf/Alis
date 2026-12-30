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
    /// <summary>
    /// The pac man screen enum
    /// </summary>
    public enum PacManScreen { /// <summary>
/// The main menu pac man screen
/// </summary>
MainMenu, /// <summary>
/// The game modes pac man screen
/// </summary>
GameModes, /// <summary>
/// The ghost challenges pac man screen
/// </summary>
GhostChallenges, /// <summary>
/// The custom maze pac man screen
/// </summary>
CustomMaze, /// <summary>
/// The high scores pac man screen
/// </summary>
HighScores, /// <summary>
/// The instructions pac man screen
/// </summary>
Instructions, /// <summary>
/// The settings pac man screen
/// </summary>
Settings, /// <summary>
/// The game pac man screen
/// </summary>
Game }

    /// <summary>
    /// The floating text class
    /// </summary>
    internal sealed class FloatingText
    {
        /// <summary>
        /// The tile
        /// </summary>
        public float TileX, TileY;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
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
    /// The pac man director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class PacManDirector : ImmediateModeGame
    {
        /// <summary>
        /// The maze
        /// </summary>
        public const float MazeX = 360f;
        /// <summary>
        /// The maze
        /// </summary>
        public const float MazeY = 76f;
        /// <summary>
        /// The tile
        /// </summary>
        public const float Tile = 20f;
        /// <summary>
        /// The tile
        /// </summary>
        public const float MazePixelWidth = MazeGrid.Width * Tile;
        /// <summary>
        /// The tile
        /// </summary>
        public const float MazePixelHeight = MazeGrid.Height * Tile;
        /// <summary>
        /// The left panel
        /// </summary>
        public const float LeftPanelX = 24f;
        /// <summary>
        /// The right panel
        /// </summary>
        public const float RightPanelX = 940f;
        /// <summary>
        /// The side panel
        /// </summary>
        public const float SidePanelY = 76f;
        /// <summary>
        /// The side panel width
        /// </summary>
        public const float SidePanelWidth = 316f;
        /// <summary>
        /// The side panel height
        /// </summary>
        public const float SidePanelHeight = 600f;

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
        /// The random
        /// </summary>
        private readonly Random _rng = new Random(1980);

        /// <summary>
        /// The color
        /// </summary>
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

        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Yellow = new Rgba(255, 226, 42);
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Cyan = new Rgba(86, 206, 255);
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Pink = new Rgba(255, 156, 220);
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Red = new Rgba(255, 64, 74);
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Orange = new Rgba(255, 164, 54);
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly Rgba Blue = new Rgba(62, 108, 255);

        /// <summary>
        /// The main menu
        /// </summary>
        private PacManScreen _screen = PacManScreen.MainMenu;
        /// <summary>
        /// The game
        /// </summary>
        private PacManGame _game;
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
        private PacManRunResult _lastResult;
        /// <summary>
        /// The last new high score
        /// </summary>
        private bool _lastNewHighScore;
        /// <summary>
        /// The block ui input
        /// </summary>
        private bool _blockUiInput;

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
        /// The chomp toggle
        /// </summary>
        private bool _chompToggle;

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
        /// The volume drag
        /// </summary>
        private int _volumeDrag;
        /// <summary>
        /// The volume
        /// </summary>
        private float _volumeX, _volumeW;

        /// <summary>
        /// The classic
        /// </summary>
        private MazeVariant _customVariant = MazeVariant.Classic;
        /// <summary>
        /// The normal
        /// </summary>
        private DifficultyPreset _customDifficulty = DifficultyPreset.Normal;
        /// <summary>
        /// The custom lives
        /// </summary>
        private int _customLives = 3;
        /// <summary>
        /// The custom starting level
        /// </summary>
        private int _customStartingLevel = 1;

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
        /// The demo maze
        /// </summary>
        private MazeGrid _demoMaze;

        /// <summary>
        /// Gets the value of the configuration
        /// </summary>
        public GameConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public PacManGame Game => _game;
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public PacManScreen Screen => _screen;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => 1280f;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => 720f;

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _demoMaze = new MazeGrid(MazeVariant.Classic);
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
        /// Returns the color using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ToColor(Rgba c, int alpha = 255) => new Color(c.R, c.G, c.B, alpha);
        /// <summary>
        /// Gets the value of the blue line
        /// </summary>
        private static Color BlueLine => new Color(54, 104, 255, 255);
        /// <summary>
        /// Gets the value of the maze fill
        /// </summary>
        private static Color MazeFill => new Color(5, 10, 48, 255);

        /// <summary>
        /// Toasts the text
        /// </summary>
        /// <param name="text">The text</param>
        private void Toast(string text)
        {
            _toastText = text ?? string.Empty;
            _toastTimer = 2.6f;
        }

        /// <summary>
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        /// <param name="interaction">The interaction</param>
        private void Sfx(string file, float scale = 1f, bool interaction = false)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            if (interaction && !_config.Settings.SfxEnabled) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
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

        /// <summary>
        /// Updates the volume drag
        /// </summary>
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

        /// <summary>
        /// Processes the game events
        /// </summary>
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

        /// <summary>
        /// Adds the floating using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        private void AddFloating(float tileX, float tileY, string text, Rgba color)
        {
            _floating.Add(new FloatingText { TileX = tileX, TileY = tileY, Text = text, Life = 1.1f, MaxLife = 1.1f, Color = color });
        }

        /// <summary>
        /// Spawns the burst using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="colors">The colors</param>
        /// <param name="count">The count</param>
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

        /// <summary>
        /// Clears the effects
        /// </summary>
        private void ClearEffects()
        {
            _floating.Clear();
            _particles.Clear();
            _flash = 0f;
        }

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void GoToScreen(PacManScreen screen)
        {
            if (screen != PacManScreen.Game) { _game = null; _paused = false; _handledResult = false; ClearEffects(); }
            _screen = screen;
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        /// <summary>
        /// Starts the mode using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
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

        /// <summary>
        /// Starts the challenge using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
        private void StartChallenge(GhostChallengeDefinition definition)
        {
            PacManGameOptions options = new PacManGameOptions
            {
                Mode = GameMode.GhostChallenge, Challenge = definition.Clone(), Variant = MazeVariant.Classic,
                Difficulty = DifficultyPreset.Normal, ReadyDelay = 1.6, EnableGhosts = true
            };
            StartGame(options);
        }

        /// <summary>
        /// Starts the custom game
        /// </summary>
        private void StartCustomGame()
        {
            PacManGameOptions options = new PacManGameOptions
            {
                Mode = GameMode.CustomMaze, Variant = _customVariant, Difficulty = _customDifficulty,
                StartingLives = _customLives, StartingLevel = _customStartingLevel, ReadyDelay = 1.6, EnableGhosts = true
            };
            StartGame(options);
        }

        /// <summary>
        /// Starts the game using the specified options
        /// </summary>
        /// <param name="options">The options</param>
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

        /// <summary>
        /// Handles the result
        /// </summary>
        private void HandleResult()
        {
            if (_game == null || !_game.GameEnded || _handledResult) return;
            _handledResult = true;
            _lastResult = _config.RecordFinished(_game);
            _lastNewHighScore = _config.LastRunNewHighScore;
        }

        /// <summary>
        /// Toggles the pause
        /// </summary>
        private void TogglePause()
        {
            if (_game == null || _game.GameEnded) return;
            _paused = !_paused;
            _game.Paused = _paused;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
        }

        /// <summary>
        /// Resumes the game
        /// </summary>
        private void ResumeGame()
        {
            if (_game == null) return;
            _paused = false;
            _game.Paused = false;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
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
            ClearEffects();
            _screenFade = 1f;
            Sfx("Audio/sfx_button.wav", 0.5f, true);
        }

        /// <summary>
        /// Leaves the game to menu
        /// </summary>
        private void LeaveGameToMenu()
        {
            if (_game != null && !_game.GameEnded)
            {
                _game.Abandon();
                _config.RecordFinished(_game);
            }
            GoToScreen(PacManScreen.MainMenu);
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key) { }
        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key) { }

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
            if (_screen == PacManScreen.Game) { HandleGameKey(key); return; }
            if (key != ConsoleKey.Escape) return;
            if (_screen == PacManScreen.MainMenu) Context?.Exit();
            else
            {
                if (_screen == PacManScreen.Settings) _config.Save();
                GoToScreen(PacManScreen.MainMenu);
            }
        }

        /// <summary>
        /// Handles the game key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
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
