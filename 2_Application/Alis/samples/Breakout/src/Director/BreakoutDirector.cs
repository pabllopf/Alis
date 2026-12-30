// --------------------------------------------------------------------------
//  File:BreakoutDirector.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - ALIS ImmediateModeGame director, input and audio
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
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class BreakoutDirector : ImmediateModeGame
    {
        /// <summary>
        /// The play
        /// </summary>
        public const float PlayX = 20f;
        /// <summary>
        /// The play
        /// </summary>
        public const float PlayY = 64f;
        /// <summary>
        /// The field width
        /// </summary>
        public const float PlayW = BreakoutGame.FieldWidth;
        /// <summary>
        /// The field height
        /// </summary>
        public const float PlayH = BreakoutGame.FieldHeight;
        /// <summary>
        /// The side
        /// </summary>
        public const float SideX = 992f;
        /// <summary>
        /// The side
        /// </summary>
        public const float SideY = 64f;
        /// <summary>
        /// The side
        /// </summary>
        public const float SideW = 272f;
        /// <summary>
        /// The side
        /// </summary>
        public const float SideH = 640f;

        /// <summary>
        /// The breakout game
        /// </summary>
        private readonly BreakoutGame _game = new BreakoutGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music started
        /// </summary>
        private bool _musicStarted;
        /// <summary>
        /// The last music volume
        /// </summary>
        private float _lastMusicVolume = -1f;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX, _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The right pressed
        /// </summary>
        private bool _leftPressed, _leftReleased, _rightPressed;
        /// <summary>
        /// The mouse active timer
        /// </summary>
        private float _mouseActiveTimer;
        /// <summary>
        /// The last pointer
        /// </summary>
        private float _lastPointerX, _lastPointerY;
        /// <summary>
        /// The right held
        /// </summary>
        private bool _leftHeld, _rightHeld;
        /// <summary>
        /// The right key down
        /// </summary>
        private bool _leftKeyDown, _rightKeyDown;
        /// <summary>
        /// The block ui input
        /// </summary>
        private bool _blockUiInput;
        /// <summary>
        /// The menu index
        /// </summary>
        private int _menuIndex;
        /// <summary>
        /// The selected mode index
        /// </summary>
        private int _selectedModeIndex;
        /// <summary>
        /// The selected level index
        /// </summary>
        private int _selectedLevelIndex = 1;
        /// <summary>
        /// The selected challenge index
        /// </summary>
        private int _selectedChallengeIndex;
        /// <summary>
        /// The main menu
        /// </summary>
        private BreakoutScreen _optionsReturn = BreakoutScreen.MainMenu;
        /// <summary>
        /// The toast timer
        /// </summary>
        private float _toastTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _toastText = string.Empty;

        /// <summary>
        /// The create theme
        /// </summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();
        /// <summary>
        /// The menu items
        /// </summary>
        private static readonly string[] MenuItems =
        {
            "PLAY", "CONTINUE", "GAME MODES", "LEVEL SELECT", "CHALLENGES", "RECORDS", "OPTIONS", "EXIT"
        };

        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public BreakoutGame Game => _game;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => 1280f;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => 720f;

        /// <summary>
        /// Initializes a new instance of the <see cref="BreakoutDirector"/> class
        /// </summary>
        static BreakoutDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>
        /// Creates the theme
        /// </summary>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = new Color(10, 12, 28, 248),
                PanelRaised = new Color(19, 22, 48, 250),
                Border = new Color(82, 98, 168, 255),
                BorderBright = new Color(78, 226, 255, 255),
                Accent = new Color(78, 226, 255, 255),
                AccentSoft = new Color(255, 96, 180, 255),
                ButtonFill = new Color(20, 24, 54, 248),
                ButtonHover = new Color(36, 44, 90, 250),
                ButtonSelected = new Color(34, 90, 128, 252),
                ButtonDisabled = new Color(14, 16, 32, 230),
                Text = new Color(234, 242, 255, 255),
                MutedText = new Color(154, 170, 210, 255),
                SelectedText = new Color(255, 248, 220, 255),
                Track = new Color(6, 8, 20, 255),
                Positive = new Color(112, 240, 156, 255),
                Negative = new Color(255, 92, 120, 255)
            };
        }

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            try
            {
                _music = CreateAudioSource("music_arcade.wav", true, _game.Settings.MusicVolume * 0.45f);
                _music.Play();
                _musicStarted = true;
                _lastMusicVolume = _game.Settings.MusicVolume * 0.45f;
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try { if (_musicStarted) _music.Stop(); }
            catch (Exception) { }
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
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file) || _game.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(4f, _game.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        /// <summary>
        /// Updates the music volume
        /// </summary>
        private void UpdateMusicVolume()
        {
            try
            {
                if (_musicStarted)
                {
                    float target = Math.Max(0f, Math.Min(100f, _game.Settings.MusicVolume)) * 0.45f;
                    if (Math.Abs(target - _lastMusicVolume) > 0.4f)
                    {
                        _music.Volume = target;
                        _lastMusicVolume = target;
                    }
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Toasts the message
        /// </summary>
        /// <param name="message">The message</param>
        private void Toast(string message)
        {
            _toastText = message ?? string.Empty;
            _toastTimer = 2.4f;
        }

        /// <summary>
        /// Enters the screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void EnterScreen(BreakoutScreen screen)
        {
            _game.Screen = screen;
            _leftHeld = _rightHeld = false;
            _leftKeyDown = _rightKeyDown = false;
            _leftPressed = false;
        }

        /// <summary>
        /// Saves the options and return
        /// </summary>
        private void SaveOptionsAndReturn()
        {
            _game.SaveProgress();
            EnterScreen(_optionsReturn);
        }

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (_toastTimer > 0f) _toastTimer = Math.Max(0f, _toastTimer - deltaTime);
            PointerState pointer = Context?.Pointer;
            _leftPressed = _leftReleased = _rightPressed = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                float nx = logical.X, ny = logical.Y;
                if (_mouseValid && (Math.Abs(nx - _lastPointerX) + Math.Abs(ny - _lastPointerY) > 0.5f)) _mouseActiveTimer = 2.2f;
                _lastPointerX = nx; _lastPointerY = ny;
                _mouseX = nx; _mouseY = ny; _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftReleased = pointer.WasReleased(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                if (pointer.WasPressed(PointerButton.Left) && _game.Screen == BreakoutScreen.Playing && InPlayfield(_mouseX, _mouseY)) _game.FireLaser();
            }
            else _mouseValid = false;
            if (_mouseActiveTimer > 0f) _mouseActiveTimer = Math.Max(0f, _mouseActiveTimer - deltaTime);

            List<string> cues = new List<string>();
            _game.DrainSoundCues(cues);
            foreach (string cue in cues) Sfx(cue);
            UpdateMusicVolume();

            if (_game.Screen == BreakoutScreen.Playing)
            {
                bool left = _leftHeld || _leftKeyDown;
                bool right = _rightHeld || _rightKeyDown;
                _game.SetPaddleControl(left, right);
                bool pointerIn = _mouseValid && InPlayfield(_mouseX, _mouseY) && _mouseActiveTimer > 0f;
                _game.SetPaddleMouse(_mouseX - PlayX, pointerIn);
                _game.Update(deltaTime);
            }
        }

        /// <summary>
        /// Ins the playfield using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool InPlayfield(float x, float y)
        {
            return x >= PlayX && x <= PlayX + PlayW && y >= PlayY && y <= PlayY + PlayH;
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float w, float h)
        {
            return _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= y && _mouseY <= y + h;
        }

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F8) { SampleLocalization.Toggle(); return; }
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            if (_game.Screen == BreakoutScreen.Playing)
            {
                if (key == ConsoleKey.Escape)
                {
                    _leftHeld = _rightHeld = false;
                    _game.Pause();
                    return;
                }
                if (key == ConsoleKey.Spacebar) { _game.LaunchBalls(); return; }
                if (key == ConsoleKey.F || key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                {
                    _game.FireLaser();
                    return;
                }
                if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _leftKeyDown = true;
                if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _rightKeyDown = true;
                if (key == ConsoleKey.F5) { _game.SaveContinue(); Toast("Game saved."); }
                return;
            }
            if (_game.Screen == BreakoutScreen.Paused)
            {
                if (key == ConsoleKey.Escape) { _game.Resume(); return; }
                if (key == ConsoleKey.F5) { _game.SaveContinue(); Toast("Game saved."); }
                return;
            }
            switch (_game.Screen)
            {
                case BreakoutScreen.MainMenu:
                    if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _menuIndex = (_menuIndex + MenuItems.Length - 1) % MenuItems.Length;
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _menuIndex = (_menuIndex + 1) % MenuItems.Length;
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ActivateMenuItem(_menuIndex);
                    else if (key == ConsoleKey.Escape) Context?.Exit();
                    break;
                case BreakoutScreen.ModeSelect:
                    if (key == ConsoleKey.Escape) EnterScreen(BreakoutScreen.MainMenu);
                    else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A || key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedModeIndex = (_selectedModeIndex + 5) % 6;
                    else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D || key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedModeIndex = (_selectedModeIndex + 1) % 6;
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) StartSelectedMode();
                    break;
                case BreakoutScreen.LevelSelect:
                    if (key == ConsoleKey.Escape) EnterScreen(BreakoutScreen.MainMenu);
                    else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _selectedLevelIndex = Math.Max(1, _selectedLevelIndex - 1);
                    else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _selectedLevelIndex = Math.Min(30, _selectedLevelIndex + 1);
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedLevelIndex = Math.Max(1, _selectedLevelIndex - 5);
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedLevelIndex = Math.Min(30, _selectedLevelIndex + 5);
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) StartSelectedLevel();
                    break;
                case BreakoutScreen.ChallengeSelect:
                    if (key == ConsoleKey.Escape) EnterScreen(BreakoutScreen.ModeSelect);
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedChallengeIndex = Math.Max(0, _selectedChallengeIndex - 1);
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedChallengeIndex = Math.Min(ChallengeDefinitions.All.Count - 1, _selectedChallengeIndex + 1);
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) StartSelectedChallenge();
                    break;
                case BreakoutScreen.Records:
                case BreakoutScreen.Options:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.SaveProgress();
                        EnterScreen(BreakoutScreen.MainMenu);
                    }
                    break;
                case BreakoutScreen.Victory:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) _game.NextLevelAfterVictory();
                    else if (key == ConsoleKey.Escape) EnterScreen(BreakoutScreen.MainMenu);
                    break;
                case BreakoutScreen.GameOver:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) { _game.RestartLevel(); }
                    else if (key == ConsoleKey.Escape) EnterScreen(BreakoutScreen.MainMenu);
                    break;
            }
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (_game.Screen != BreakoutScreen.Playing) return;
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _leftHeld = true;
            if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _rightHeld = true;
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) { _leftHeld = false; _leftKeyDown = false; }
            if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) { _rightHeld = false; _rightKeyDown = false; }
        }

        /// <summary>
        /// Activates the menu item using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void ActivateMenuItem(int index)
        {
            Sfx("sfx_toggle.wav", 0.7f);
            switch (Math.Max(0, Math.Min(MenuItems.Length - 1, index)))
            {
                case 0: _game.StartClassic(); break;
                case 1:
                    if (!_game.ContinueRun()) Toast("No saved run available.");
                    break;
                case 2: EnterScreen(BreakoutScreen.ModeSelect); break;
                case 3: EnterScreen(BreakoutScreen.LevelSelect); break;
                case 4: EnterScreen(BreakoutScreen.ChallengeSelect); break;
                case 5: EnterScreen(BreakoutScreen.Records); break;
                case 6: _optionsReturn = BreakoutScreen.MainMenu; EnterScreen(BreakoutScreen.Options); break;
                default: Context?.Exit(); break;
            }
        }

        /// <summary>
        /// Starts the selected mode
        /// </summary>
        private void StartSelectedMode()
        {
            BreakoutMode mode = (BreakoutMode)Math.Max(0, Math.Min(5, _selectedModeIndex));
            if (mode == BreakoutMode.Challenge) { EnterScreen(BreakoutScreen.ChallengeSelect); return; }
            _game.StartMode(mode);
        }

        /// <summary>
        /// Starts the selected level
        /// </summary>
        private void StartSelectedLevel()
        {
            if (_selectedLevelIndex < 1 || _selectedLevelIndex > LevelDefinitions.All.Count) return;
            _game.StartLevel(_selectedLevelIndex);
        }

        /// <summary>
        /// Starts the selected challenge
        /// </summary>
        private void StartSelectedChallenge()
        {
            IReadOnlyList<ChallengeDefinition> list = ChallengeDefinitions.All;
            ChallengeDefinition def = list[Math.Max(0, Math.Min(list.Count - 1, _selectedChallengeIndex))];
            _game.StartChallenge(def.Id);
        }
    }
}
