// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RuinsDirector.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Ruins of Tartarus dungeon-crawler
    ///     sample. Renders procedural dungeon tiles, animated sprite sheets, portals, particles,
    ///     HUD/minimap/boss bar and menus, and translates keyboard and pointer input into
    ///     <see cref="RuinsInput" /> snapshots.
    /// </summary>
    public sealed class RuinsDirector : ImmediateModeGame
    {
        /// <summary>
        /// The menu width
        /// </summary>
        private const float MenuWidth = 460f;
        /// <summary>
        /// The menu item height
        /// </summary>
        private const float MenuItemHeight = 54f;
        /// <summary>
        /// The menu spacing
        /// </summary>
        private const float MenuSpacing = 10f;
        /// <summary>
        /// The menu title height
        /// </summary>
        private const float MenuTitleHeight = 68f;
        /// <summary>
        /// The main menu top
        /// </summary>
        private const float MainMenuTopY = 352f;
        /// <summary>
        /// The pause menu top
        /// </summary>
        private const float PauseMenuTopY = 200f;
        /// <summary>
        /// The pause menu title height
        /// </summary>
        private const float PauseMenuTitleHeight = 120f;
        /// <summary>
        /// The clear menu top
        /// </summary>
        private const float ClearMenuTopY = 140f;
        /// <summary>
        /// The clear menu title height
        /// </summary>
        private const float ClearMenuTitleHeight = 196f;
        /// <summary>
        /// The game over menu top
        /// </summary>
        private const float GameOverMenuTopY = 176f;
        /// <summary>
        /// The game over menu title height
        /// </summary>
        private const float GameOverMenuTitleHeight = 142f;
        /// <summary>
        /// The victory menu top
        /// </summary>
        private const float VictoryMenuTopY = 176f;
        /// <summary>
        /// The victory menu title height
        /// </summary>
        private const float VictoryMenuTitleHeight = 142f;

        /// <summary>
        /// The create ruins theme
        /// </summary>
        private readonly UiWidgetTheme _ruinsTheme = CreateRuinsTheme();
        /// <summary>
        /// The ruins game
        /// </summary>
        private readonly RuinsGame _game = new RuinsGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The background
        /// </summary>
        private Image _backgroundA;
        /// <summary>
        /// The background
        /// </summary>
        private Image _backgroundB;
        /// <summary>
        /// The menu icon
        /// </summary>
        private Image _menuIcon;
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music playing
        /// </summary>
        private bool _musicPlaying;
        /// <summary>
        /// The empty
        /// </summary>
        private string _musicTrack = string.Empty;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The pickup flash
        /// </summary>
        private float _pickupFlash;
        /// <summary>
        /// The wave flash
        /// </summary>
        private float _waveFlash;
        /// <summary>
        /// The debug
        /// </summary>
        private bool _debug;
        /// <summary>
        /// The help open
        /// </summary>
        private bool _helpOpen;
        /// <summary>
        /// The auto shot path
        /// </summary>
        private string _autoShotPath;
        /// <summary>
        /// The auto shot frame
        /// </summary>
        private int _autoShotFrame;
        /// <summary>
        /// The frame counter
        /// </summary>
        private int _frameCounter;
        /// <summary>
        /// The up
        /// </summary>
        private bool _up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
        /// <summary>
        /// The pressed attack
        /// </summary>
        private bool _pressedAttack;
        /// <summary>
        /// The pressed heavy
        /// </summary>
        private bool _pressedHeavy;
        /// <summary>
        /// The pressed dash
        /// </summary>
        private bool _pressedDash;
        /// <summary>
        /// The pressed shoot
        /// </summary>
        private bool _pressedShoot;
        /// <summary>
        /// The pressed potion
        /// </summary>
        private bool _pressedPotion;
        /// <summary>
        /// The pressed interact
        /// </summary>
        private bool _pressedInteract;
        /// <summary>
        /// The menu
        /// </summary>
        private RuinsScreen _lastScreen = RuinsScreen.Menu;

        /// <summary>Gets the pure game simulation driven by this director.</summary>
        public RuinsGame Game => _game;

        /// <summary>Gets or sets whether the F3 debug overlay is visible.</summary>
        public bool DebugOverlay
        {
            get => _debug;
            set => _debug = value;
        }

        /// <summary>Gets or sets whether the F1 input guide and asset codex overlay is visible.</summary>
        public bool HelpOverlay
        {
            get => _helpOpen;
            set => _helpOpen = value;
        }

        /// <summary>Gets the logical design width.</summary>
        protected override float DesignWidth => RuinsGame.DesignWidth;

        /// <summary>Gets the logical design height.</summary>
        protected override float DesignHeight => RuinsGame.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static RuinsDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads persistent images and starts the menu music.</summary>
        protected override void OnGameStart()
        {
            _backgroundA = TryLoadImage("Sprites/Background/Frame001.bmp");
            _backgroundB = TryLoadImage("Sprites/Background/Frame002.bmp");
            _menuIcon = TryLoadImage("Sprites/Icons/Players/Blacksmith_M_Icon.bmp");
            if (_menuIcon == null)
            {
                _menuIcon = TryLoadImage("Sprites/Icons/Players/Default-Icon-Player.bmp");
            }

            _time = 0f;
            string screen = Environment.GetEnvironmentVariable("ALIS_RUINS_SCREEN");
            if (string.Equals(screen, "game", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(screen, "play", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(screen, "debug", StringComparison.OrdinalIgnoreCase))
            {
                _game.StartGame();
                _debug = string.Equals(screen, "debug", StringComparison.OrdinalIgnoreCase);
            }
            else if (string.Equals(screen, "help", StringComparison.OrdinalIgnoreCase))
            {
                _helpOpen = true;
            }

            _autoShotPath = Environment.GetEnvironmentVariable("ALIS_RUINS_SHOT");
            _autoShotFrame = 30;
            string shotFrame = Environment.GetEnvironmentVariable("ALIS_RUINS_SHOT_FRAME");
            if (!string.IsNullOrWhiteSpace(shotFrame) && int.TryParse(shotFrame, out int parsedFrame))
            {
                _autoShotFrame = Math.Max(1, parsedFrame);
            }

            _frameCounter = 0;
            UpdateMusic();
        }

        /// <summary>Builds the frame input, advances the simulation, plays sound cues and switches music.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_pickupFlash > 0f) _pickupFlash = Math.Max(0f, _pickupFlash - deltaTime);
            if (_waveFlash > 0f) _waveFlash = Math.Max(0f, _waveFlash - deltaTime);
            _frameCounter++;
            if (!string.IsNullOrEmpty(_autoShotPath) && _frameCounter == _autoShotFrame &&
                Context != null && Context.GraphicManager != null)
            {
                Context.GraphicManager.CaptureFramePath = _autoShotPath;
                Context.GraphicManager.CaptureFrameDelay = 1;
                Context.GraphicManager.ExitAfterCapture = true;
                _autoShotPath = null;
            }

            if (_helpOpen)
            {
                ClearEdges();
                UpdateMusic();
                return;
            }

            bool pointerUsedByMenu = HandlePointer();
            if (_game.Screen == RuinsScreen.Playing)
            {
                RuinsInput input = BuildInput(pointerUsedByMenu);
                _game.Update(deltaTime, input);
            }
            else
            {
                ClearEdges();
            }

            List<string> cues = _game.DrainSoundEvents();
            for (int i = 0; i < cues.Count && i < 6; i++)
            {
                PlayCue(cues[i]);
            }

            UpdateMusic();
            if (_lastScreen != _game.Screen)
            {
                ClearEdges();
                _lastScreen = _game.Screen;
            }
        }

        /// <summary>Routes key presses to fullscreen/debug toggles, gameplay actions or menus.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.F11)
            {
                ToggleFullscreen();
                return;
            }

            if (key == ConsoleKey.F3)
            {
                _debug = !_debug;
                return;
            }

            if (key == ConsoleKey.F1 || (key == ConsoleKey.Tab && _game.Screen != RuinsScreen.Playing))
            {
                _helpOpen = !_helpOpen;
                ClearEdges();
                return;
            }

            if (_helpOpen)
            {
                if (key == ConsoleKey.Escape)
                {
                    _helpOpen = false;
                }

                return;
            }

            UpdateMovement(key, true);
            if (_game.Screen == RuinsScreen.Playing)
            {
                if (key == ConsoleKey.Escape || key == ConsoleKey.P)
                {
                    _game.Pause();
                    ClearEdges();
                    return;
                }

                if (key == ConsoleKey.J || key == ConsoleKey.Spacebar)
                {
                    _pressedAttack = true;
                }
                else if (key == ConsoleKey.K)
                {
                    _pressedHeavy = true;
                }
                else if (key == ConsoleKey.L)
                {
                    _pressedDash = true;
                }
                else if (key == ConsoleKey.F)
                {
                    _pressedShoot = true;
                }
                else if (key == ConsoleKey.H)
                {
                    _pressedPotion = true;
                }
                else if (key == ConsoleKey.E)
                {
                    _pressedInteract = true;
                }

                return;
            }

            switch (_game.Screen)
            {
                case RuinsScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case RuinsScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case RuinsScreen.DungeonClear:
                    NavigateOrActivate(key, _game.DungeonClearMenu, ActivateDungeonClearMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case RuinsScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case RuinsScreen.Victory:
                    NavigateOrActivate(key, _game.VictoryMenu, ActivateVictoryMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps movement flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateMovement(key, true);
        }

        /// <summary>Clears movement flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
        }

        /// <summary>Stops music playback on exit.</summary>
        protected override void OnGameExit()
        {
            StopMusic();
        }

        /// <summary>Renders the current screen directly into a batch (used by headless tests).</summary>
        /// <param name="ui">Target UI batch.</param>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, RuinsGame.DesignWidth, RuinsGame.DesignHeight));
        }

        /// <summary>Runs the persistent asset/music initialization path for headless tests.</summary>
        internal void StartForTest()
        {
            OnGameStart();
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _up = down;
            }
            else if (key == ConsoleKey.S || key == ConsoleKey.DownArrow)
            {
                _down = down;
            }
            else if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _left = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _right = down;
            }
        }

        /// <summary>
        /// Clears the edges
        /// </summary>
        private void ClearEdges()
        {
            _pressedAttack = false;
            _pressedHeavy = false;
            _pressedDash = false;
            _pressedShoot = false;
            _pressedPotion = false;
            _pressedInteract = false;
        }

        /// <summary>
        /// Builds the input using the specified pointer used by menu
        /// </summary>
        /// <param name="pointerUsedByMenu">The pointer used by menu</param>
        /// <returns>The input</returns>
        private RuinsInput BuildInput(bool pointerUsedByMenu)
        {
            RuinsInput input = new RuinsInput
            {
                MoveX = (_right ? 1f : 0f) - (_left ? 1f : 0f),
                MoveY = (_down ? 1f : 0f) - (_up ? 1f : 0f),
                AttackPressed = _pressedAttack,
                HeavyPressed = _pressedHeavy,
                DashPressed = _pressedDash,
                ShootPressed = _pressedShoot,
                PotionPressed = _pressedPotion,
                InteractPressed = _pressedInteract
            };

            if (Context != null && Context.Pointer != null && Context.Pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
                if (logical.X >= RuinsGame.BoardX && logical.X <= RuinsGame.ArenaRight &&
                    logical.Y >= RuinsGame.BoardY && logical.Y <= RuinsGame.ArenaBottom)
                {
                    input.AimValid = true;
                    input.AimX = logical.X;
                    input.AimY = logical.Y;
                }

                if (!pointerUsedByMenu)
                {
                    if (Context.Pointer.WasPressed(PointerButton.Left))
                    {
                        input.AttackPressed = true;
                    }

                    if (Context.Pointer.WasPressed(PointerButton.Right))
                    {
                        input.ShootPressed = true;
                    }
                }
            }

            ClearEdges();
            return input;
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
        private static void NavigateOrActivate(ConsoleKey key, UiMenu menu, Action activate)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                activate();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Enter Dungeon")
            {
                _game.StartGame();
                PlayCue("Accept-001");
            }
            else if (item == "Quit")
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Activates the pause menu
        /// </summary>
        private void ActivatePauseMenu()
        {
            string item = _game.PauseMenu.SelectedItem;
            if (item == "Resume")
            {
                _game.Resume();
                PlayCue("Accept-001");
            }
            else if (item == "Restart")
            {
                _game.StartGame();
                PlayCue("Accept-001");
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlayCue("Cancel-001");
            }
        }

        /// <summary>
        /// Activates the dungeon clear menu
        /// </summary>
        private void ActivateDungeonClearMenu()
        {
            string item = _game.DungeonClearMenu.SelectedItem;
            if (item == "Descend Deeper")
            {
                _game.AdvanceDungeon();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlayCue("Cancel-001");
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Try Again")
            {
                _game.StartGame();
                PlayCue("Accept-001");
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlayCue("Cancel-001");
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            string item = _game.VictoryMenu.SelectedItem;
            if (item == "Enter Again")
            {
                _game.StartGame();
                PlayCue("Accept-001");
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlayCue("Cancel-001");
            }
        }

        /// <summary>Handles pointer clicks on menus. Returns true when the click was consumed by a menu.</summary>
        /// <returns>True when a menu consumed the pointer press.</returns>
        private bool HandlePointer()
        {
            if (Context == null || Context.Pointer == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return false;
            }

            if (_game.Screen == RuinsScreen.Playing)
            {
                return false;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            switch (_game.Screen)
            {
                case RuinsScreen.Menu:
                    return TryPointer(_game.MainMenu, point, MainMenuTopY, MenuTitleHeight, ActivateMainMenu);
                case RuinsScreen.Paused:
                    return TryPointer(_game.PauseMenu, point, PauseMenuTopY, PauseMenuTitleHeight, ActivatePauseMenu);
                case RuinsScreen.DungeonClear:
                    return TryPointer(_game.DungeonClearMenu, point, ClearMenuTopY, ClearMenuTitleHeight,
                        ActivateDungeonClearMenu);
                case RuinsScreen.GameOver:
                    return TryPointer(_game.GameOverMenu, point, GameOverMenuTopY, GameOverMenuTitleHeight,
                        ActivateGameOverMenu);
                case RuinsScreen.Victory:
                    return TryPointer(_game.VictoryMenu, point, VictoryMenuTopY, VictoryMenuTitleHeight,
                        ActivateVictoryMenu);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="activate">The activate</param>
        /// <returns>The bool</returns>
        private static bool TryPointer(UiMenu menu, Vector2F point, float topY, float titleHeight, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY, MenuWidth, MenuItemHeight, MenuSpacing,
                titleHeight);
            if (hit < 0)
            {
                return false;
            }

            menu.Select(hit);
            activate();
            return true;
        }

        /// <summary>
        /// Updates the music
        /// </summary>
        private void UpdateMusic()
        {
            string desired = _game.Screen == RuinsScreen.Playing || _game.Screen == RuinsScreen.Paused ||
                             _game.Screen == RuinsScreen.DungeonClear
                ? "Sounds/Dungeon-001.wav"
                : "Sounds/Menu-001.wav";
            if (_musicTrack == desired)
            {
                return;
            }

            StopMusic();
            _musicTrack = desired;
            try
            {
                _music = CreateAudioSource(desired, true, 32f);
                _music.Play();
                _musicPlaying = true;
            }
            catch (Exception)
            {
                _musicPlaying = false;
            }
        }

        /// <summary>
        /// Stops the music
        /// </summary>
        private void StopMusic()
        {
            if (!_musicPlaying)
            {
                return;
            }

            try
            {
                _music.Stop();
            }
            catch (Exception)
            {
            }

            _musicPlaying = false;
        }

        /// <summary>
        /// Plays the cue using the specified cue
        /// </summary>
        /// <param name="cue">The cue</param>
        private void PlayCue(string cue)
        {
            if (string.IsNullOrEmpty(cue))
            {
                return;
            }

            float volume = 48f;
            if (cue.StartsWith("Boss", StringComparison.Ordinal))
            {
                volume = 70f;
            }
            else if (cue.StartsWith("Sword", StringComparison.Ordinal))
            {
                volume = 42f;
            }
            else if (cue.StartsWith("Enemy", StringComparison.Ordinal))
            {
                volume = 34f;
            }
            else if (cue.StartsWith("Portal", StringComparison.Ordinal) || cue.StartsWith("Round", StringComparison.Ordinal))
            {
                volume = 55f;
            }
            else if (cue.StartsWith("Dash", StringComparison.Ordinal))
            {
                volume = 44f;
            }

            if (cue == "Hit-002")
            {
                _hurtFlash = Math.Max(_hurtFlash, 0.18f);
            }
            else if (cue == "Take-001" || cue == "Accept-001")
            {
                _pickupFlash = Math.Max(_pickupFlash, 0.22f);
            }
            else if (cue == "Portal-001" || cue == "Round-001")
            {
                _waveFlash = Math.Max(_waveFlash, 0.26f);
            }

            PlaySound("Sounds/" + cue + ".wav", volume);
        }

        /// <summary>
        /// Toggles the fullscreen
        /// </summary>
        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        /// <summary>
        /// Gets the image using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string resource)
        {
            if (string.IsNullOrEmpty(resource))
            {
                return null;
            }

            if (_images.TryGetValue(resource, out Image cached))
            {
                return cached;
            }

            Image loaded = TryLoadImage(resource);
            _images[resource] = loaded;
            return loaded;
        }

        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            if (_helpOpen)
            {
                DrawHelpOverlay(ui);
                return;
            }

            if (_game.Screen == RuinsScreen.Menu)
            {
                DrawMainMenu(ui);
                return;
            }

            DrawBackdrop(ui);
            DrawWorld(ui);

            if (_game.Screen != RuinsScreen.Playing)
            {
                DrawModalScreen(ui);
                return;
            }

            DrawHud(ui);
            DrawBanner(ui);
            if (_debug)
            {
                DrawDebugOverlay(ui);
            }

            DrawScreenFlashes(ui);
        }

        /// <summary>
        /// Creates the ruins theme
        /// </summary>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateRuinsTheme()
        {
            return new UiWidgetTheme
            {
                PanelFill = new Color(14, 11, 10, 255),
                PanelRaised = new Color(24, 18, 15, 255),
                Border = new Color(132, 96, 46, 255),
                BorderBright = new Color(250, 206, 110, 255),
                Accent = new Color(255, 208, 112, 255),
                AccentSoft = new Color(178, 132, 228, 255),
                ButtonFill = new Color(30, 22, 19, 255),
                ButtonHover = new Color(54, 38, 26, 255),
                ButtonSelected = new Color(98, 64, 28, 255),
                ButtonDisabled = new Color(26, 22, 20, 255),
                Text = new Color(246, 238, 218, 255),
                MutedText = new Color(190, 174, 146, 255),
                SelectedText = new Color(255, 248, 226, 255),
                Track = new Color(8, 6, 9, 255),
                Positive = new Color(150, 240, 172, 255),
                Negative = new Color(255, 112, 112, 255),
                Shape = UiWidgetShape.Ornate
            };
        }

        /// <summary>
        /// Menus the panel height using the specified count
        /// </summary>
        /// <param name="count">The count</param>
        /// <param name="titleHeight">The title height</param>
        /// <returns>The float</returns>
        private static float MenuPanelHeight(int count, float titleHeight)
        {
            float items = count <= 0 ? 0f : count * MenuItemHeight + (count - 1) * MenuSpacing;
            return titleHeight + items + 16f;
        }

        /// <summary>
        /// Ises the pointer over using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The bool</returns>
        private bool IsPointerOver(float x, float y, float width, float height)
        {
            if (Context?.Pointer == null || !Context.Pointer.HasData)
            {
                return false;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            return point.X >= x && point.X <= x + width && point.Y >= y && point.Y <= y + height;
        }

        /// <summary>
        /// Draws the themed menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="title">The title</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="titleScale">The title scale</param>
        /// <param name="titleOffsetY">The title offset</param>
        /// <param name="header">The header</param>
        private void DrawThemedMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            float titleHeight, float titleScale, float titleOffsetY, Action header = null)
        {
            float panelX = centerX - MenuWidth * 0.5f;
            float panelHeight = MenuPanelHeight(menu.Count, titleHeight);
            UiWidgets.Panel(ui, panelX, topY, MenuWidth, panelHeight, _ruinsTheme, true, true);
            if (!string.IsNullOrEmpty(title))
            {
                float lineHeight = BitmapFont.LineHeight * titleScale;
                float titleY = titleOffsetY >= 0f
                    ? topY + titleOffsetY
                    : topY + Math.Max(10f, (Math.Min(titleHeight, 72f) - lineHeight) * 0.5f);
                ui.Text(title, centerX, titleY, _ruinsTheme.BorderBright, titleScale, UiTextAlign.Center);
            }

            header?.Invoke();
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY, MenuWidth, MenuItemHeight, MenuSpacing,
                    titleHeight);
                bool selected = i == menu.SelectedIndex;
                bool hovered = IsPointerOver(rect.X, rect.Y, rect.Width, rect.Height);
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected, hovered,
                    _ruinsTheme, 1.4f);
            }
        }

        /// <summary>
        /// Draws the chip auto using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="accent">The accent</param>
        /// <param name="scale">The scale</param>
        /// <param name="height">The height</param>
        /// <param name="minWidth">The min width</param>
        private void DrawChipAuto(UiBatch ui, float x, float y, string label, Color? accent = null,
            float scale = 0.95f, float height = 26f, float minWidth = 64f)
        {
            string translated = SampleLocalization.Translate(label);
            float width = Math.Max(minWidth, translated.Length * 8f * Math.Max(0.65f, scale) + 22f);
            UiWidgets.Chip(ui, x, y, width, height, label, _ruinsTheme, accent, scale);
        }

        /// <summary>
        /// Draws the language chip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rightX">The right</param>
        /// <param name="y">The </param>
        private void DrawLanguageChip(UiBatch ui, float rightX, float y)
        {
            string hint = SampleLocalization.LanguageHint;
            float width = Math.Max(150f, hint.Length * 8f * 0.95f + 26f);
            UiWidgets.Chip(ui, rightX - width, y, width, 28f, hint, _ruinsTheme, _ruinsTheme.AccentSoft, 0.95f);
        }

        /// <summary>
        /// Draws the modal screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawModalScreen(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, RuinsGame.DesignWidth, RuinsGame.DesignHeight, 218, new Color(5, 4, 10, 255));
            switch (_game.Screen)
            {
                case RuinsScreen.Paused:
                    DrawPausedOverlay(ui);
                    break;
                case RuinsScreen.DungeonClear:
                    DrawDungeonClearOverlay(ui);
                    break;
                case RuinsScreen.GameOver:
                    DrawGameOverOverlay(ui);
                    break;
                case RuinsScreen.Victory:
                    DrawVictoryOverlay(ui);
                    break;
            }

            DrawLanguageChip(ui, 1276f, 26f);
        }

        /// <summary>
        /// Draws the paused overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPausedOverlay(UiBatch ui)
        {
            DrawThemedMenu(ui, _game.PauseMenu, 640f, PauseMenuTopY, "PAUSED", PauseMenuTitleHeight, 1.8f, 14f,
                () =>
                {
                    ui.Text("Round " + _game.Wave + "/" + _game.TotalRounds + "  •  " + _game.Dungeon.Name, 640f,
                        PauseMenuTopY + 58f, new Color(228, 232, 244, 255), 1.05f, UiTextAlign.Center);
                });
        }

        /// <summary>
        /// Draws the game over overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameOverOverlay(UiBatch ui)
        {
            DrawAnimatedPortal(ui, 640f, 126f, _time, new Color(255, 96, 110, 255), false, 1.0f);
            DrawThemedMenu(ui, _game.GameOverMenu, 640f, GameOverMenuTopY, "THE RUINS CLAIM YOU",
                GameOverMenuTitleHeight, 1.7f, 12f, () =>
                {
                    ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f,
                        GameOverMenuTopY + 52f, new Color(255, 232, 170, 255), 1.25f, UiTextAlign.Center);
                    ui.Text("Dungeon " + _game.DungeonNumber + "/" + _game.DungeonCount + "  •  " +
                            _game.Dungeon.Name, 640f, GameOverMenuTopY + 84f,
                        new Color(200, 206, 224, 255), 1.0f, UiTextAlign.Center);
                });
        }

        /// <summary>
        /// Draws the victory overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVictoryOverlay(UiBatch ui)
        {
            DrawAnimatedPortal(ui, 640f, 126f, _time, new Color(255, 224, 130, 255), true, 1.0f);
            DrawThemedMenu(ui, _game.VictoryMenu, 640f, VictoryMenuTopY, "TARTARUS CONQUERED",
                VictoryMenuTitleHeight, 1.7f, 12f, () =>
                {
                    ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f,
                        VictoryMenuTopY + 52f, new Color(255, 232, 170, 255), 1.25f, UiTextAlign.Center);
                    ui.Text("All five dungeons cleared in " + FormatTime(_game.Elapsed), 640f,
                        VictoryMenuTopY + 84f, new Color(200, 226, 216, 255), 1.0f, UiTextAlign.Center);
                });
        }

        /// <summary>
        /// Draws the screen flashes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawScreenFlashes(UiBatch ui)
        {
            if (_game.Health <= 1)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 7f);
                int alpha = 48 + (int) (44f * pulse);
                Color red = new Color(220, 32, 44, alpha);
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, 10f, red);
                ui.Rect(0f, RuinsGame.DesignHeight - 10f, RuinsGame.DesignWidth, 10f, red);
                ui.Rect(0f, 0f, 10f, RuinsGame.DesignHeight, red);
                ui.Rect(RuinsGame.DesignWidth - 10f, 0f, 10f, RuinsGame.DesignHeight, red);
            }

            if (_waveFlash > 0f)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(152, 220, 255, (int) Math.Min(42f, _waveFlash * 165f)));
            }

            if (_pickupFlash > 0f)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(255, 224, 138, (int) Math.Min(48f, _pickupFlash * 200f)));
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(80f, _hurtFlash * 300f)));
            }
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image background = ((int) (_time * 1.5f) % 2 == 0) ? _backgroundA : _backgroundB;
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(190, 184, 205, 255));
            }
            else
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(14, 18, 30, 255));
            }

            ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(6, 8, 16, 175));
            ui.Rect(0f, 0f, RuinsGame.DesignWidth, 150f, new Color(4, 6, 12, 150));
            ui.Rect(0f, 560f, RuinsGame.DesignWidth, 160f, new Color(4, 6, 12, 180));

            // Decorative portal behind the title.
            DrawAnimatedPortal(ui, 640f, 178f, _time * 0.8f, new Color(255, 214, 128, 255), true, 1.1f);
            if (_menuIcon != null)
            {
                ui.Image(_menuIcon, 576f, 30f, 128f, 128f);
            }
            else
            {
                DrawCenteredSheet(ui, null, 640f, 98f, 112f, 112f, 2, 2, 0, new Color(255, 224, 150, 255));
            }

            ui.Text("RUINS OF TARTARUS", 640f, 218f, new Color(255, 218, 150, 255), 3.2f, UiTextAlign.Center);
            ui.Text("DESCEND  •  SURVIVE THE ROUNDS  •  FIND THE PORTAL", 640f, 272f,
                new Color(224, 228, 242, 255), 1.15f, UiTextAlign.Center);
            ui.Text("Five themed dungeons await below the mossy stones", 640f, 298f,
                new Color(184, 196, 220, 255), 1.05f, UiTextAlign.Center);

            DrawThemedMenu(ui, _game.MainMenu, 640f, MainMenuTopY, "MAIN MENU", MenuTitleHeight, 1.6f, -1f);

            // Hero roster strip: every character portrait in the pack, with the Blacksmith highlighted.
            ui.Text("CHAMPIONS OF THE RUINS", 640f, 568f, new Color(226, 198, 142, 255), 1.0f,
                UiTextAlign.Center);
            DrawPortraitRoster(ui, 640f, 590f, 40f, 4f);

            ui.Text("WASD MOVE  •  J/SPACE SWORD  •  K WHIRL  •  L DASH  •  F/RMB BOLT  •  H POTION  •  F1 GUIDE",
                640f, 672f, new Color(212, 220, 238, 255), 1.0f, UiTextAlign.Center);
            DrawLanguageChip(ui, 1276f, 26f);
        }

        /// <summary>
        /// Draws the portrait roster using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="spacing">The spacing</param>
        private void DrawPortraitRoster(UiBatch ui, float centerX, float y, float size, float spacing)
        {
            string[] portraits = RuinsAssetCatalog.HeroPortraits;
            float total = portraits.Length * size + (portraits.Length - 1) * spacing;
            float startX = centerX - total * 0.5f;
            for (int i = 0; i < portraits.Length; i++)
            {
                Image icon = GetImage(portraits[i]);
                float x = startX + i * (size + spacing);
                bool selected = portraits[i] == "Sprites/Icons/Players/Blacksmith_M_Icon.bmp";
                if (icon != null)
                {
                    Color tint = selected
                        ? new Color(255, 244, 214, 255)
                        : new Color(168, 170, 186, 190);
                    float drawSize = icon.Width <= 8 && icon.Height <= 8 ? 22f : size;
                    float drawX = x + (size - drawSize) * 0.5f;
                    float drawY = y + (size - drawSize) * 0.5f;
                    ui.ImageRegion(icon, drawX, drawY, drawSize, drawSize, 0f, 0f, icon.Width, icon.Height, tint);
                }
                else
                {
                    ui.Rect(x + 4f, y + 4f, size - 8f, size - 8f, new Color(120, 128, 150, 220));
                }

                if (selected)
                {
                    ui.Outline(x - 2f, y - 2f, size + 4f, size + 4f, 2f, new Color(255, 220, 140, 230));
                }
            }
        }

        /// <summary>
        /// Draws the dungeon clear overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDungeonClearOverlay(UiBatch ui)
        {
            DrawThemedMenu(ui, _game.DungeonClearMenu, 640f, ClearMenuTopY, "DUNGEON CLEARED",
                ClearMenuTitleHeight, 1.8f, 54f, () =>
                {
                    DrawAnimatedPortal(ui, 640f, ClearMenuTopY + 34f, _time, new Color(255, 224, 140, 255),
                        true, 0.72f);
                    ui.Text(_game.Dungeon.Name, 640f, ClearMenuTopY + 90f, new Color(228, 238, 255, 255), 1.3f,
                        UiTextAlign.Center);
                    ui.Text("Clear bonus +" + _game.LastClearBonus + "   •   Score " + _game.Score, 640f,
                        ClearMenuTopY + 118f, new Color(190, 238, 204, 255), 1.05f, UiTextAlign.Center);
                    ui.Text("The way deeper opens before you...", 640f, ClearMenuTopY + 144f,
                        new Color(186, 196, 220, 255), 1.0f, UiTextAlign.Center);
                });
        }

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBackdrop(UiBatch ui)
        {
            Image background = ((int) (_time * 1.2f) % 2 == 0) ? _backgroundA : _backgroundB;
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(120, 118, 140, 255));
            }
            else
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(12, 14, 22, 255));
            }

            ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(6, 8, 16, 130));

            // Dark frame around the board, with the dungeon accent glow in the board backdrop.
            ui.Rect(RuinsGame.BoardX - 6f, RuinsGame.BoardY - 6f,
                RuinsGame.GridWidth * RuinsGame.TileSize + 12f,
                RuinsGame.GridHeight * RuinsGame.TileSize + 12f,
                new Color(8, 10, 16, 255));

            // Original box tile anchors the four corners of the playfield frame.
            Image box = GetImage(RuinsAssetCatalog.DefaultBox);
            if (box != null)
            {
                float right = RuinsGame.BoardX + RuinsGame.GridWidth * RuinsGame.TileSize - 16f;
                float bottom = RuinsGame.BoardY + RuinsGame.GridHeight * RuinsGame.TileSize - 16f;
                ui.ImageRegion(box, RuinsGame.BoardX - 8f, RuinsGame.BoardY - 8f, 24f, 24f, 0f, 0f, box.Width,
                    box.Height);
                ui.ImageRegion(box, right, RuinsGame.BoardY - 8f, 24f, 24f, 0f, 0f, box.Width, box.Height);
                ui.ImageRegion(box, RuinsGame.BoardX - 8f, bottom, 24f, 24f, 0f, 0f, box.Width, box.Height);
                ui.ImageRegion(box, right, bottom, 24f, 24f, 0f, 0f, box.Width, box.Height);
            }
        }

        /// <summary>
        /// Draws the world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorld(UiBatch ui)
        {
            float shx = _game.ShakeX;
            float shy = _game.ShakeY;
            DrawBoard(ui, shx, shy);
            DrawRoomMarkers(ui, shx, shy);
            DrawDecorations(ui, shx, shy);
            DrawBreakables(ui, shx, shy);
            DrawExitPortal(ui, shx, shy);
            DrawPendingSpawns(ui, shx, shy);
            DrawPickups(ui, shx, shy);
            DrawShots(ui, shx, shy);
            DrawEnemies(ui, shx, shy);
            DrawPlayer(ui, shx, shy);
            DrawParticles(ui, shx, shy);
            DrawFloatingTexts(ui, shx, shy);
        }

        /// <summary>
        /// Draws the board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawBoard(UiBatch ui, float shx, float shy)
        {
            RuinsDungeonDef def = _game.Dungeon;
            Image floor = GetImage(def.FloorResource);
            Image wall = GetImage(def.WallResource);
            RuinsDungeonMap map = _game.Map;
            float tile = RuinsGame.TileSize;

            for (int y = 0; y < RuinsGame.GridHeight; y++)
            {
                for (int x = 0; x < RuinsGame.GridWidth; x++)
                {
                    float px = RuinsGame.BoardX + x * tile + shx;
                    float py = RuinsGame.BoardY + y * tile + shy;
                    bool isWall = map.IsWall(x, y);
                    float checker = (x + y) % 2 == 0 ? 1f : 0.92f;
                    if (isWall)
                    {
                        Color wallTint = ScaleColor(def.WallTint, checker);
                        if (wall != null)
                        {
                            ui.ImageRegion(wall, px, py, tile, tile, 0f, 0f, wall.Width, wall.Height, wallTint);
                        }
                        else
                        {
                            DrawDefaultBoxTile(ui, px, py, tile, wallTint);
                        }
                    }
                    else
                    {
                        Color floorTint = ScaleColor(def.FloorTint, checker);
                        if (floor != null)
                        {
                            ui.ImageRegion(floor, px, py, tile, tile, 0f, 0f, floor.Width, floor.Height, floorTint);
                        }
                        else
                        {
                            DrawDefaultBoxTile(ui, px, py, tile, floorTint);
                        }
                    }
                }
            }

            // Subtle ambient haze at the edges of the board.
            ui.Rect(RuinsGame.BoardX + shx, RuinsGame.BoardY + shy, RuinsGame.GridWidth * tile, 10f,
                new Color(0, 0, 0, 80));
            ui.Rect(RuinsGame.BoardX + shx, RuinsGame.ArenaBottom - 10f + shy, RuinsGame.GridWidth * tile, 10f,
                new Color(0, 0, 0, 80));

            ui.Outline(RuinsGame.BoardX - 2f + shx, RuinsGame.BoardY - 2f + shy,
                RuinsGame.GridWidth * tile + 4f, RuinsGame.GridHeight * tile + 4f, 3f,
                WithAlpha(def.Accent, 200));
        }

        /// <summary>
        /// Draws the default box tile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="tint">The tint</param>
        private void DrawDefaultBoxTile(UiBatch ui, float x, float y, float size, Color tint)
        {
            Image box = GetImage(RuinsAssetCatalog.DefaultBox);
            if (box != null)
            {
                ui.ImageRegion(box, x, y, size, size, 0f, 0f, box.Width, box.Height, tint);
            }
            else
            {
                ui.Rect(x, y, size, size, new Color((int) tint.R / 2, (int) tint.G / 2, (int) tint.B / 2, 255));
            }
        }

        /// <summary>
        /// Draws the room markers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawRoomMarkers(UiBatch ui, float shx, float shy)
        {
            RuinsDungeonMap map = _game.Map;
            Color accent = _game.Dungeon.Accent;
            int cleared = _game.ClearedRounds;

            for (int i = 0; i < map.EncounterRooms.Count; i++)
            {
                RuinsRoom room = map.EncounterRooms[i];
                if (i < cleared)
                {
                    ui.Outline(room.WorldX + shx, room.WorldY + shy, room.WorldWidth, room.WorldHeight, 1.5f,
                        new Color(120, 200, 150, 60));
                    continue;
                }

                if (i == cleared)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5f);
                    int alpha = 60 + (int) (70f * pulse);
                    ui.Outline(room.WorldX + shx, room.WorldY + shy, room.WorldWidth, room.WorldHeight, 2.5f,
                        new Color((int) accent.R, (int) accent.G, (int) accent.B, alpha));
                }
            }

            if (_game.RoundActive && _game.ActiveRoom != null)
            {
                RuinsRoom room = _game.ActiveRoom;
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 9f);
                int alpha = 150 + (int) (80f * pulse);
                ui.Rect(room.WorldX + shx, room.WorldY + shy, room.WorldWidth, room.WorldHeight,
                    new Color(255, 70, 70, 16));
                ui.Outline(room.WorldX + shx, room.WorldY + shy, room.WorldWidth, room.WorldHeight, 4f,
                    new Color(255, 96, 96, alpha));
                ui.Outline(room.WorldX + 3f + shx, room.WorldY + 3f + shy, room.WorldWidth - 6f,
                    room.WorldHeight - 6f, 1.5f, new Color(255, 210, 180, alpha / 2));
                ui.Text("ROOM SEALED", room.CenterWorldX + shx, room.WorldY - 20f + shy,
                    new Color(255, 190, 180, 240), 1.0f, UiTextAlign.Center);
            }
            else if (cleared < _game.TotalRounds && cleared < map.EncounterRooms.Count)
            {
                RuinsRoom next = map.EncounterRooms[cleared];
                float bob = (float) Math.Sin(_time * 4f) * 4f;
                ui.Text("ENCOUNTER " + (cleared + 1), next.CenterWorldX + shx, next.WorldY - 20f + bob + shy,
                    WithAlpha(accent, 220), 1.0f, UiTextAlign.Center);
            }

            RuinsRoom start = map.StartRoom;
            if (start != null)
            {
                ui.Outline(start.WorldX + shx, start.WorldY + shy, start.WorldWidth, start.WorldHeight, 1.5f,
                    new Color(130, 220, 190, 45));
            }
        }

        /// <summary>
        /// Draws the decorations using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawDecorations(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsDecor> decorations = _game.Decorations;
            for (int i = 0; i < decorations.Count; i++)
            {
                RuinsDecor decor = decorations[i];
                Image image = GetImage(decor.SpriteResource);
                float size = 16f * decor.Scale * 1.75f;
                float bob = (float) Math.Sin(_time * 1.4f + decor.Phase) * 1.2f;
                float x = decor.X - size * 0.5f + shx;
                float y = decor.Y - size * 0.5f + bob + shy;
                Color tint = decor.Tint;
                if (image != null)
                {
                    ui.ImageRegion(image, x, y, size, size, 0f, 0f, image.Width, image.Height, tint);
                }
                else
                {
                    ui.Rect(x + size * 0.2f, y + size * 0.2f, size * 0.6f, size * 0.6f,
                        new Color((int) tint.R, (int) tint.G, (int) tint.B, 180));
                }
            }
        }

        /// <summary>
        /// Draws the breakables using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawBreakables(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsBreakable> breakables = _game.Breakables;
            for (int i = 0; i < breakables.Count; i++)
            {
                RuinsBreakable breakable = breakables[i];
                if (!breakable.Alive)
                {
                    continue;
                }

                Image image = GetImage(breakable.SpriteResource);
                float size = 34f;
                float x = breakable.X - size * 0.5f + shx;
                float y = breakable.Y - size * 0.5f + shy;
                ui.Rect(breakable.X - 13f + shx, breakable.Y + 8f + shy, 26f, 8f, new Color(0, 0, 0, 90));
                Color tint = breakable.HitFlash > 0f
                    ? new Color(255, 255, 255, 255)
                    : new Color(255, 255, 255, 235);
                if (image != null)
                {
                    ui.ImageRegion(image, x, y, size, size, 0f, 0f, image.Width, image.Height, tint);
                }
                else
                {
                    ui.Rect(x + 5f, y + 5f, size - 10f, size - 10f, new Color(176, 134, 92, 255));
                }

                if (breakable.HitFlash > 0f)
                {
                    ui.Outline(x - 2f, y - 2f, size + 4f, size + 4f, 2f, new Color(255, 248, 210, 220));
                }
            }
        }

        /// <summary>
        /// Draws the exit portal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawExitPortal(UiBatch ui, float shx, float shy)
        {
            float x = _game.ExitX + shx;
            float y = _game.ExitY + shy;
            bool open = _game.ExitOpen;
            Color color = open ? new Color(255, 224, 140, 255) : new Color(120, 126, 150, 255);

            // Pedestal glow.
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 4f);
            ui.Rect(x - 34f, y - 6f, 68f, 12f, new Color(0, 0, 0, 80));
            ui.Outline(x - 30f - pulse * 4f, y - 30f - pulse * 4f, 60f + pulse * 8f, 60f + pulse * 8f,
                open ? 3f : 2f, new Color((int) color.R, (int) color.G, (int) color.B, open ? 210 : 130));

            DrawAnimatedPortal(ui, x, y, _time * (open ? 1.6f : 0.35f), color, open, open ? 1f : 0.82f);

            if (open)
            {
                ui.Text("EXIT OPEN", x, y + 40f, new Color(255, 232, 160, 250), 1.0f, UiTextAlign.Center);
                if ((int) (_time * 2f) % 2 == 0)
                {
                    ui.Text("ENTER", x, y + 58f, new Color(200, 255, 220, 230), 0.95f, UiTextAlign.Center);
                }
            }
            else
            {
                ui.Text("SEALED", x, y + 40f, new Color(210, 184, 184, 230), 0.95f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the animated portal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="phase">The phase</param>
        /// <param name="color">The color</param>
        /// <param name="active">The active</param>
        /// <param name="scale">The scale</param>
        private void DrawAnimatedPortal(UiBatch ui, float centerX, float centerY, float phase, Color color,
            bool active, float scale)
        {
            Image portal = GetImage(active ? "Sprites/Decoration/Start-001.bmp" : "Sprites/Decoration/Start-002.bmp");
            float pulse = 1f + 0.07f * (float) Math.Sin(phase * 3.2f);
            float size = 52f * scale * pulse;
            float rotation = phase * (active ? 110f : 35f);
            if (portal != null)
            {
                ui.ImageRegion(portal, centerX - size * 0.5f, centerY - size * 0.5f, size, size, 0f, 0f,
                    portal.Width, portal.Height, new Color((int) color.R, (int) color.G, (int) color.B, 255),
                    rotation);
            }
            else
            {
                DrawCenteredSheet(ui, null, centerX, centerY, size, size, 1, 1, 0, color, rotation);
            }

            // Four orbiting motes around the portal frame.
            int orbCount = active ? 6 : 3;
            float radius = 31f * scale * pulse;
            for (int i = 0; i < orbCount; i++)
            {
                float angle = phase * (active ? 2.4f : 0.9f) + i * (float) (Math.PI * 2.0 / orbCount);
                float ox = centerX + (float) Math.Cos(angle) * radius;
                float oy = centerY + (float) Math.Sin(angle) * radius * 0.72f;
                float orb = active ? 7f : 5f;
                ui.Rect(ox - orb * 0.5f, oy - orb * 0.5f, orb, orb,
                    new Color((int) color.R, (int) color.G, (int) color.B, active ? 220 : 150));
            }
        }

        /// <summary>
        /// Draws the pending spawns using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawPendingSpawns(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsPendingSpawn> pending = _game.PendingSpawns;
            Image portal = GetImage("Sprites/Decoration/Start-002.bmp");
            for (int i = 0; i < pending.Count; i++)
            {
                RuinsPendingSpawn spawn = pending[i];
                float progress = spawn.TotalDelay > 0f
                    ? 1f - Math.Max(0f, spawn.Delay) / spawn.TotalDelay
                    : 1f;
                float x = spawn.X + shx;
                float y = spawn.Y + shy;
                Color color = EnemyAccentColor(spawn.Kind);
                float size = 26f + 26f * progress;
                if (portal != null)
                {
                    ui.ImageRegion(portal, x - size * 0.5f, y - size * 0.5f, size, size, 0f, 0f,
                        portal.Width, portal.Height, new Color((int) color.R, (int) color.G, (int) color.B, 180),
                        _time * 240f);
                }

                ui.Outline(x - size * 0.45f, y - size * 0.45f, size * 0.9f, size * 0.9f, 2f,
                    new Color((int) color.R, (int) color.G, (int) color.B, 160));
            }
        }

        /// <summary>
        /// Draws the pickups using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawPickups(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsPickup> pickups = _game.Pickups;
            for (int i = 0; i < pickups.Count; i++)
            {
                RuinsPickup pickup = pickups[i];
                string resource = pickup.Kind == RuinsPickupKind.Heart
                    ? "Sprites/Items/Heart-001.bmp"
                    : pickup.Kind == RuinsPickupKind.Potion
                        ? RuinsAssetCatalog.PotionSprite((int) (pickup.X + pickup.Y))
                        : "Sprites/Items/Coin-001.bmp";
                Image image = GetImage(resource);
                if (image == null)
                {
                    image = GetImage(RuinsAssetCatalog.ItemIcons[1]);
                }
                float bob = (float) Math.Sin(_time * 4.2f + pickup.X * 0.05f) * 3f;
                float size = 30f;
                float fade = pickup.Lifetime - pickup.Age;
                int alpha = fade < 4f && (int) (_time * 12f) % 2 == 0 ? 120 : 255;
                float x = pickup.X - size * 0.5f + shx;
                float y = pickup.Y - size * 0.5f + bob + shy;
                Color glow = pickup.Kind == RuinsPickupKind.Heart
                    ? new Color(255, 96, 120, 50)
                    : pickup.Kind == RuinsPickupKind.Potion
                        ? new Color(255, 120, 220, 50)
                        : new Color(255, 226, 130, 45);
                ui.Rect(pickup.X - 13f + shx, pickup.Y + 8f + shy, 26f, 7f, new Color(0, 0, 0, 80));
                ui.Rect(pickup.X - 17f + shx, pickup.Y - 17f + bob + shy, 34f, 34f, glow);
                int frame = (int) (_time * 7f + pickup.X * 0.03f) % 2;
                if (image != null)
                {
                    ui.ImageRegion(image, x, y, size, size, frame * 16f, 0f, 16f, 16f,
                        new Color(255, 255, 255, alpha));
                }
                else
                {
                    Color color = pickup.Kind == RuinsPickupKind.Heart
                        ? new Color(255, 96, 120, alpha)
                        : pickup.Kind == RuinsPickupKind.Potion
                            ? new Color(230, 120, 240, alpha)
                            : new Color(255, 214, 90, alpha);
                    ui.Rect(x + 6f, y + 6f, 18f, 18f, color);
                }
            }
        }

        /// <summary>
        /// Draws the shots using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawShots(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsShot> shots = _game.Shots;
            for (int i = 0; i < shots.Count; i++)
            {
                RuinsShot shot = shots[i];
                float x = shot.X + shx;
                float y = shot.Y + shy;
                float angle = (float) (Math.Atan2(shot.Vy, shot.Vx) * 180.0 / Math.PI);
                float speed = (float) Math.Sqrt(shot.Vx * shot.Vx + shot.Vy * shot.Vy);
                Color glowColor = shot.Hostile ? new Color(255, 90, 110, 110) : new Color(255, 226, 130, 110);
                if (speed > 1f)
                {
                    float len = Math.Min(20f, speed * 0.035f);
                    ui.Line(x, y, x - shot.Vx / speed * len, y - shot.Vy / speed * len, 2.5f, glowColor);
                }

                ui.Rect(x - 9f, y - 9f, 18f, 18f, new Color((int) glowColor.R, (int) glowColor.G, (int) glowColor.B, 55));
                string resource = "Sprites/Bullets/Bullet-00" + Math.Max(1, Math.Min(7, shot.SpriteIndex)) + ".bmp";
                Image bullet = GetImage(resource);
                if (bullet == null)
                {
                    bullet = GetImage("Sprites/Bullets/Default-Icon-Bullet.bmp");
                }

                float size = shot.Hostile ? 16f : 15f;
                if (bullet != null)
                {
                    ui.ImageRegion(bullet, x - size * 0.5f, y - size * 0.5f, size, size, 0f, 0f,
                        bullet.Width, bullet.Height, null, angle);
                }
                else
                {
                    ui.Rect(x - 5f, y - 5f, 10f, 10f,
                        shot.Hostile ? new Color(255, 100, 120, 255) : new Color(255, 230, 150, 255));
                }
            }
        }

        /// <summary>
        /// Draws the enemies using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawEnemies(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsEnemy> enemies = _game.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                RuinsEnemy enemy = enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float x = enemy.X + shx;
                float y = enemy.Y + shy;
                Color accent = EnemyAccentColor(enemy.Kind);
                DrawEnemyTelegraph(ui, enemy, x, y, accent);
                DrawEnemyShadow(ui, enemy, x, y);

                Color flash = enemy.HitFlash > 0f
                    ? new Color(255, 255, 255, 255)
                    : new Color(255, 255, 255, 255);
                float spawnFade = enemy.SpawnTimer > 0f ? Math.Max(0.25f, 1f - enemy.SpawnTimer / 0.22f) : 1f;
                Color tint = new Color(flash.R, flash.G, flash.B, (int) (255f * spawnFade));
                float bob = (float) Math.Sin(enemy.AnimationTime * 5.5f + enemy.Id) * 2f;
                float hopY = enemy.HopZ;

                if (enemy.Kind == RuinsEnemyKind.Boss)
                {
                    Image bossSheet = GetImage("Sprites/Enemys/Mushroom-001.bmp");
                    float pulse = 1f + 0.04f * (float) Math.Sin(enemy.AnimationTime * 6f);
                    float size = 112f * pulse;
                    Color bossTint = enemy.BossPhase >= 3
                        ? new Color(255, 140, 156, 255)
                        : enemy.BossPhase == 2
                            ? new Color(240, 176, 220, 255)
                            : new Color(214, 190, 255, 255);
                    if (enemy.HitFlash > 0f)
                    {
                        bossTint = new Color(255, 255, 255, 255);
                    }

                    int frame = ((int) (enemy.AnimationTime * 7f) % 4);
                    DrawCenteredSheet(ui, bossSheet, x, y - hopY, size, size, 2, 2, frame, bossTint);
                    if (enemy.BossPhase >= 2)
                    {
                        float aura = 60f + enemy.BossPhase * 10f;
                        ui.Outline(x - aura, y - aura, aura * 2f, aura * 2f, 2f,
                            new Color(255, 90, 120, 150));
                    }

                    if (enemy.State == RuinsEnemyState.Windup)
                    {
                        DrawSmallLabel(ui, enemy.BossPattern.ToString().ToUpperInvariant(), x, y - 78f,
                            new Color(255, 210, 160, 255));
                    }
                }
                else
                {
                    Image sheet;
                    float size;
                    int cols;
                    int rows;
                    int frame;
                    float yOff = bob;
                    switch (enemy.Kind)
                    {
                        case RuinsEnemyKind.Bat:
                            sheet = GetImage("Sprites/Pets/Bat-001/Bat-001.bmp");
                            size = 40f;
                            cols = 2;
                            rows = 1;
                            frame = (int) (enemy.AnimationTime * 11f) % 2;
                            yOff = bob * 1.8f;
                            break;
                        case RuinsEnemyKind.Eye:
                            sheet = GetImage("Sprites/Pets/Eye-001/Eye-001.bmp");
                            size = 44f;
                            cols = 2;
                            rows = 1;
                            frame = (int) (enemy.AnimationTime * 7f) % 2;
                            yOff = (float) Math.Sin(enemy.AnimationTime * 3.2f + enemy.Id) * 4f;
                            break;
                        case RuinsEnemyKind.Slime:
                            sheet = GetImage(enemy.IsSmall
                                ? "Sprites/Pets/Slime-002/Slime-002.bmp"
                                : "Sprites/Pets/Slime-001/Slime-001.bmp");
                            size = enemy.IsSmall ? 28f : 46f;
                            cols = 2;
                            rows = 1;
                            frame = (int) (enemy.AnimationTime * 7f) % 2;
                            break;
                        default:
                            sheet = GetImage("Sprites/Enemys/Mushroom-001.bmp");
                            size = 48f;
                            cols = 2;
                            rows = 2;
                            frame = (int) (enemy.AnimationTime * 7f + enemy.Id) % 4;
                            break;
                    }

                    if (enemy.State == RuinsEnemyState.Stunned)
                    {
                        ui.Outline(x - size * 0.45f, y - size * 0.45f - hopY, size * 0.9f, size * 0.9f, 2f,
                            new Color(255, 244, 180, 180));
                    }

                    DrawCenteredSheet(ui, sheet, x, y - hopY + yOff, size, size, cols, rows, frame, tint);
                    if (enemy.HitFlash > 0f)
                    {
                        ui.Outline(x - size * 0.42f, y - size * 0.42f - hopY, size * 0.84f, size * 0.84f, 2.5f,
                            new Color(255, 255, 255, 210));
                    }
                }

                if (!enemy.IsBoss && enemy.Health < enemy.MaxHealth)
                {
                    float w = 30f;
                    float ratio = enemy.HealthRatio;
                    ui.Rect(x - w * 0.5f, y - 34f, w, 5f, new Color(20, 16, 24, 200));
                    ui.Rect(x - w * 0.5f, y - 34f, w * ratio, 5f, new Color(255, 108, 120, 255));
                }

                if (enemy.SpawnTimer > 0f)
                {
                    float t = 1f - enemy.SpawnTimer / 0.22f;
                    ui.Outline(x - 24f * t, y - 24f * t, 48f * t, 48f * t, 2f, WithAlpha(accent, 180));
                }
            }
        }

        /// <summary>
        /// Draws the enemy shadow using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawEnemyShadow(UiBatch ui, RuinsEnemy enemy, float x, float y)
        {
            float w = enemy.IsBoss ? 74f : enemy.Radius * 2.3f;
            float h = enemy.IsBoss ? 20f : 9f;
            ui.Rect(x - w * 0.5f, y + enemy.Radius * 0.55f, w, h, new Color(0, 0, 0, 85));
        }

        /// <summary>
        /// Draws the enemy telegraph using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="accent">The accent</param>
        private void DrawEnemyTelegraph(UiBatch ui, RuinsEnemy enemy, float x, float y, Color accent)
        {
            if (enemy.State != RuinsEnemyState.Windup)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 20f);
            int alpha = 140 + (int) (90f * pulse);
            if (enemy.IsBoss)
            {
                if (enemy.BossPattern == RuinsBossPattern.Charge)
                {
                    float dx = enemy.FacingX;
                    float dy = enemy.FacingY;
                    float len = 190f;
                    ui.Line(x, y, x + dx * len, y + dy * len, 5f, new Color(255, 96, 96, alpha));
                    ui.Outline(x + dx * len - 10f, y + dy * len - 10f, 20f, 20f, 2f,
                        new Color(255, 180, 140, alpha));
                }
                else if (enemy.BossPattern == RuinsBossPattern.Slam)
                {
                    float radius = 108f + enemy.BossPhase * 18f;
                    ui.Rect(x - radius, y - radius, radius * 2f, radius * 2f, new Color(255, 120, 80, 24));
                    ui.Outline(x - radius, y - radius, radius * 2f, radius * 2f, 3f,
                        new Color(255, 140, 96, alpha));
                }
                else
                {
                    ui.Outline(x - 66f, y - 66f, 132f, 132f, 3f, new Color(255, 110, 140, alpha));
                }

                return;
            }

            float size = (enemy.Radius + 10f) * 2f;
            ui.Outline(x - size * 0.5f, y - size * 0.5f, size, size, 2.5f, WithAlpha(accent, alpha));
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawPlayer(UiBatch ui, float shx, float shy)
        {
            float x = _game.PlayerX + shx;
            float y = _game.PlayerY + shy;

            // Dash echoes.
            if (_game.DashActive)
            {
                for (int i = 1; i <= 3; i++)
                {
                    float trailX = x - _game.FacingX * i * 13f;
                    float trailY = y - _game.FacingY * i * 13f;
                    ui.Rect(trailX - 14f, trailY - 14f, 28f, 28f,
                        new Color(100, 228, 255, 80 - i * 18));
                }
            }

            ui.Rect(x - 17f, y + 13f, 34f, 9f, new Color(0, 0, 0, 95));

            bool blinking = _game.InvulnerableSeconds > 0f && !_game.DashActive &&
                            ((int) (_time * 16f) % 2 == 0);
            int alpha = blinking ? 140 : 255;
            float bob = _game.PlayerMoving ? (float) Math.Sin(_game.PlayerAnimationTime * 13f) * 1.8f : 0f;
            Image sheet = GetImage("Sprites/Players/Blacksmith-001/Blacksmith-001.bmp");
            int frame = _game.PlayerMoving ? (int) (_game.PlayerAnimationTime * 10f) % 4 : 0;
            float size = 48f;
            float spin = _game.WhirlwindActive ? _game.PlayerSpinAngle : 0f;
            DrawCenteredSheet(ui, sheet, x, y + bob, size, size, 2, 2, frame,
                new Color(255, 255, 255, alpha), spin);
            if (sheet == null)
            {
                ui.Rect(x - 15f, y - 15f, 30f, 30f, new Color(120, 220, 255, alpha));
            }

            if (_game.DashActive)
            {
                ui.Outline(x - 22f, y - 22f, 44f, 44f, 2.5f, new Color(110, 232, 255, 220));
            }

            if (_game.WhirlwindActive)
            {
                DrawWhirlwind(ui, x, y);
            }
            else if (_game.IsAttacking)
            {
                DrawSwordSwing(ui, x, y);
            }
        }

        /// <summary>
        /// Draws the sword swing using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawSwordSwing(UiBatch ui, float x, float y)
        {
            float progress = Math.Clamp(_game.AttackProgress, 0f, 1f);
            float eased = progress * progress * (3f - 2f * progress);
            float halfArc = _game.AttackArc * 0.5f;
            float angle = _game.AttackAngle - halfArc + _game.AttackArc * eased;
            Color accent = _game.AttackStep >= 3
                ? new Color(255, 214, 128, 255)
                : new Color(168, 236, 255, 255);
            Color trail = new Color((int) accent.R, (int) accent.G, (int) accent.B, 150);

            float startAngle = _game.AttackAngle - halfArc;
            int segments = 8;
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float) (segments - 1);
                float a = (startAngle + (_game.AttackArc * eased - 0f) * t) * 0.01745329f;
                float radius = _game.AttackRange * 0.82f;
                float px = x + (float) Math.Cos(a) * radius;
                float py = y + (float) Math.Sin(a) * radius;
                ui.Rect(px - 2.5f, py - 2.5f, 5f, 5f, trail);
            }

            float rad = angle * 0.01745329f;
            float swordRadius = 30f;
            Image sword = GetImage("Sprites/Weapons/Sword-001.bmp");
            float sizeW = _game.AttackStep >= 3 ? 52f : 46f;
            float sx = x + (float) Math.Cos(rad) * swordRadius;
            float sy = y + (float) Math.Sin(rad) * swordRadius;
            if (sword != null)
            {
                int frame = _game.AttackStep >= 3 ? 1 : 0;
                ui.ImageRegion(sword, sx - sizeW * 0.5f, sy - 15f, sizeW, 30f, frame * 16f, 0f, 16f, 16f,
                    new Color(255, 255, 255, 255), angle);
            }
            else
            {
                float endX = x + (float) Math.Cos(rad) * (_game.AttackRange * 0.9f);
                float endY = y + (float) Math.Sin(rad) * (_game.AttackRange * 0.9f);
                ui.Line(x, y, endX, endY, 4f, accent);
            }
        }

        /// <summary>
        /// Draws the whirlwind using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawWhirlwind(UiBatch ui, float x, float y)
        {
            Color accent = _game.Dungeon.Accent;
            ui.Outline(x - 88f, y - 88f, 176f, 176f, 3f,
                new Color((int) accent.R, (int) accent.G, (int) accent.B, 190));
            ui.Outline(x - 70f, y - 70f, 140f, 140f, 2f, new Color(255, 255, 255, 120));
            Image sword = GetImage("Sprites/Weapons/Sword-001.bmp");
            for (int i = 0; i < 2; i++)
            {
                float angle = _game.PlayerSpinAngle + i * 180f;
                float rad = angle * 0.01745329f;
                float sx = x + (float) Math.Cos(rad) * 46f;
                float sy = y + (float) Math.Sin(rad) * 46f;
                if (sword != null)
                {
                    ui.ImageRegion(sword, sx - 27f, sy - 15f, 54f, 30f, 0f, 0f, 16f, 16f, null, angle);
                }
                else
                {
                    ui.Line(x, y, x + (float) Math.Cos(rad) * 80f, y + (float) Math.Sin(rad) * 80f, 4f,
                        new Color(255, 240, 200, 220));
                }
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawParticles(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                float sx = p.Position.X + shx;
                float sy = p.Position.Y + shy;
                if (sx < -60f || sx > RuinsGame.DesignWidth + 60f || sy < -60f || sy > RuinsGame.DesignHeight + 60f)
                {
                    continue;
                }

                float size = Math.Max(1f, p.CurrentSize);
                Color color = p.CurrentColor;
                if (color.A < 4)
                {
                    continue;
                }

                switch (p.Shape)
                {
                    case ParticleShape.Ring:
                        ui.Outline(sx - size * 0.5f, sy - size * 0.5f, size, size, 2.2f, color);
                        break;
                    case ParticleShape.Spark:
                    {
                        float vx = p.Velocity.X;
                        float vy = p.Velocity.Y;
                        float speed = (float) Math.Sqrt(vx * vx + vy * vy);
                        if (speed > 1f)
                        {
                            float len = size * 1.9f;
                            ui.Line(sx, sy, sx - vx / speed * len, sy - vy / speed * len,
                                Math.Max(1f, size * 0.35f), color);
                        }
                        else
                        {
                            ui.Rect(sx - size * 0.3f, sy - size * 0.3f, size * 0.6f, size * 0.6f, color);
                        }

                        break;
                    }
                    case ParticleShape.Debris:
                    {
                        float rad = p.Rotation * 0.01745329f;
                        float dx = (float) Math.Cos(rad) * size * 0.85f;
                        float dy = (float) Math.Sin(rad) * size * 0.85f;
                        ui.Line(sx - dx, sy - dy, sx + dx, sy + dy, Math.Max(1.5f, size * 0.38f), color);
                        break;
                    }
                    default:
                        ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, color);
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the floating texts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawFloatingTexts(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<RuinsFloatingText> texts = _game.Effects.FloatingTexts;
            for (int i = 0; i < texts.Count; i++)
            {
                RuinsFloatingText entry = texts[i];
                float progress = entry.MaxLife > 0f ? 1f - entry.Life / entry.MaxLife : 1f;
                int alpha = (int) (255f * Math.Max(0.15f, 1f - progress * progress));
                Color color = new Color((int) entry.Color.R, (int) entry.Color.G, (int) entry.Color.B, alpha);
                ui.Text(entry.Text, entry.X + shx, entry.Y - progress * 34f + shy, color, entry.Scale,
                    UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            RuinsDungeonDef def = _game.Dungeon;
            Color accent = def.Accent;

            // Top-left dungeon card.
            UiWidgets.Panel(ui, 56f, 6f, 430f, 64f, _ruinsTheme, false, false);
            DrawChipAuto(ui, 68f, 12f, "DUNGEON " + _game.DungeonNumber + "/" + _game.DungeonCount, accent, 0.95f,
                24f, 150f);
            ui.Text(def.Name, 68f, 42f, new Color(246, 240, 224, 255), 1.25f);

            // Center card: hearts, energy bar and potions.
            UiWidgets.Panel(ui, 500f, 6f, 468f, 64f, _ruinsTheme, false, false);
            Image heart = GetImage(RuinsAssetCatalog.ItemIcons[2]);
            for (int i = 0; i < RuinsGame.MaxHealth; i++)
            {
                float hx = 516f + i * 27f;
                if (heart != null)
                {
                    Color heartTint = i < _game.Health
                        ? new Color(255, 255, 255, 255)
                        : new Color(72, 68, 82, 190);
                    ui.ImageRegion(heart, hx, 12f, 24f, 24f, 0f, 0f, heart.Width, heart.Height, heartTint);
                }
                else
                {
                    ui.Rect(hx + 4f, 14f, 20f, 20f,
                        i < _game.Health ? new Color(255, 96, 120, 255) : new Color(60, 60, 74, 255));
                }
            }

            float energyRatio = _game.Energy / RuinsGame.MaxEnergy;
            ui.Text("ENERGY", 660f, 10f, new Color(214, 204, 184, 255), 0.95f);
            UiWidgets.ProgressBar(ui, 660f, 34f, 164f, 16f, Math.Clamp(energyRatio, 0f, 1f),
                energyRatio >= 0.3f ? WithAlpha(accent, 255) : _ruinsTheme.Negative, _ruinsTheme, 4);

            Image backpack = GetImage("Sprites/Icons/UI/Backpack.bmp");
            if (backpack != null)
            {
                ui.ImageRegion(backpack, 846f, 18f, 26f, 26f, 0f, 0f, backpack.Width, backpack.Height,
                    new Color(226, 216, 194, 240));
            }

            Image potion = GetImage(RuinsAssetCatalog.PotionIcon(_game.Potions + _game.DungeonNumber));
            if (potion == null)
            {
                potion = GetImage(RuinsAssetCatalog.ItemIcons[1]);
            }

            if (potion != null)
            {
                ui.ImageRegion(potion, 876f, 20f, 24f, 24f, 0f, 0f, potion.Width, potion.Height);
            }
            else
            {
                ui.Rect(876f, 24f, 18f, 18f, new Color(230, 120, 240, 255));
            }

            ui.Text("x" + _game.Potions, 904f, 22f, new Color(255, 196, 238, 255), 1.2f);

            // Top-right score card.
            UiWidgets.Panel(ui, 982f, 6f, 294f, 64f, _ruinsTheme, false, false);
            ui.Text("SCORE", 996f, 10f, new Color(214, 204, 186, 255), 0.95f);
            ui.Text(_game.Score.ToString("000000"), 996f, 30f, new Color(255, 232, 160, 255), 1.4f);
            Image coinIcon = GetImage(RuinsAssetCatalog.ItemIcons[0]);
            if (coinIcon != null)
            {
                ui.ImageRegion(coinIcon, 1072f, 31f, 22f, 22f, 0f, 0f, coinIcon.Width, coinIcon.Height);
            }

            ui.Text("WAVE " + _game.Wave + "/" + _game.TotalRounds, 1262f, 10f, new Color(238, 234, 220, 255), 1.0f,
                UiTextAlign.Right);
            ui.Text("BEST " + _game.BestScore, 1262f, 34f, new Color(186, 174, 152, 255), 0.95f, UiTextAlign.Right);

            DrawSidebar(ui, accent);
            DrawFooter(ui, accent);
        }

        /// <summary>
        /// Draws the sidebar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="accent">The accent</param>
        private void DrawSidebar(UiBatch ui, Color accent)
        {
            const float x = 1118f;
            const float y = 78f;
            const float w = 158f;
            const float h = 576f;
            UiWidgets.Panel(ui, x, y, w, h, _ruinsTheme, false, false);
            DrawChipAuto(ui, x + 8f, y + 8f, "MAP", accent, 0.9f, 24f, 60f);

            float miniX = x + 12f;
            float miniY = y + 40f;
            float cell = 6.1f;
            ui.Rect(miniX - 3f, miniY - 3f, RuinsGame.GridWidth * cell + 6f, RuinsGame.GridHeight * cell + 6f,
                new Color(4, 5, 9, 255));
            ui.Outline(miniX - 3f, miniY - 3f, RuinsGame.GridWidth * cell + 6f, RuinsGame.GridHeight * cell + 6f,
                1.5f, WithAlpha(accent, 180));
            RuinsDungeonMap map = _game.Map;
            for (int gy = 0; gy < RuinsGame.GridHeight; gy++)
            {
                for (int gx = 0; gx < RuinsGame.GridWidth; gx++)
                {
                    if (map.IsWall(gx, gy))
                    {
                        continue;
                    }

                    Color floorColor = new Color(
                        (int) _game.Dungeon.FloorTint.R / 2,
                        (int) _game.Dungeon.FloorTint.G / 2,
                        (int) _game.Dungeon.FloorTint.B / 2, 210);
                    ui.Rect(miniX + gx * cell, miniY + gy * cell, cell, cell, floorColor);
                }
            }

            DrawMinimapRoom(ui, map.StartRoom, miniX, miniY, cell, new Color(110, 220, 170, 210));
            for (int i = 0; i < map.EncounterRooms.Count; i++)
            {
                Color color = i < _game.ClearedRounds
                    ? new Color(90, 140, 110, 150)
                    : new Color(255, 110, 110, 210);
                DrawMinimapRoom(ui, map.EncounterRooms[i], miniX, miniY, cell, color);
            }

            for (int i = 0; i < map.SafeRooms.Count; i++)
            {
                DrawMinimapRoom(ui, map.SafeRooms[i], miniX, miniY, cell, new Color(100, 170, 240, 180));
            }

            DrawMinimapRoom(ui, map.ExitRoom, miniX, miniY, cell,
                _game.ExitOpen ? new Color(255, 224, 130, 230) : new Color(150, 130, 90, 190));

            for (int i = 0; i < map.Obstacles.Count; i++)
            {
                RuinsObstacle obstacle = map.Obstacles[i];
                ui.Rect(miniX + (obstacle.CenterX - RuinsGame.BoardX) / RuinsGame.TileSize * cell,
                    miniY + (obstacle.CenterY - RuinsGame.BoardY) / RuinsGame.TileSize * cell, cell, cell,
                    new Color(30, 30, 40, 230));
            }

            // Exit marker blinks while open.
            float exitCellX = (_game.ExitX - RuinsGame.BoardX) / RuinsGame.TileSize;
            float exitCellY = (_game.ExitY - RuinsGame.BoardY) / RuinsGame.TileSize;
            if (_game.ExitOpen || (int) (_time * 3f) % 2 == 0)
            {
                ui.Rect(miniX + exitCellX * cell - 2f, miniY + exitCellY * cell - 2f, cell + 4f, cell + 4f,
                    _game.ExitOpen ? new Color(255, 240, 170, 255) : new Color(210, 170, 90, 200));
            }

            // Enemies and player on the minimap.
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RuinsEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float ex = (enemy.X - RuinsGame.BoardX) / RuinsGame.TileSize;
                float ey = (enemy.Y - RuinsGame.BoardY) / RuinsGame.TileSize;
                Color color = enemy.IsBoss ? new Color(255, 70, 110, 255) : new Color(255, 120, 104, 235);
                float size = enemy.IsBoss ? 7f : 4f;
                ui.Rect(miniX + ex * cell - size * 0.5f, miniY + ey * cell - size * 0.5f, size, size, color);
            }

            float playerCellX = (_game.PlayerX - RuinsGame.BoardX) / RuinsGame.TileSize;
            float playerCellY = (_game.PlayerY - RuinsGame.BoardY) / RuinsGame.TileSize;
            ui.Rect(miniX + playerCellX * cell - 3f, miniY + playerCellY * cell - 3f, 6f, 6f,
                new Color(255, 255, 255, 255));
            ui.Outline(miniX + playerCellX * cell - 4f, miniY + playerCellY * cell - 4f, 8f, 8f, 1f,
                new Color(120, 240, 255, 230));

            DrawChipAuto(ui, x + 8f, 203f, "OBJECTIVE", accent, 0.9f, 24f, 106f);
            float objectiveY = 233f;
            if (_game.RoundActive)
            {
                ui.Text("Defeat every enemy\nin this sealed room.", x + 8f, objectiveY,
                    new Color(255, 196, 196, 255), 0.9f);
            }
            else if (_game.ClearedRounds >= _game.TotalRounds)
            {
                ui.Text("All rounds cleared!\nFind the golden exit\nportal and descend.", x + 8f, objectiveY,
                    new Color(255, 232, 160, 255), 0.9f);
            }
            else
            {
                ui.Text("Clear round " + (_game.ClearedRounds + 1) + " of " + _game.TotalRounds +
                        "\nand find the next\nencounter chamber.", x + 8f, objectiveY,
                    new Color(226, 234, 250, 255), 0.9f);
            }

            ui.Text("ROUNDS " + _game.ClearedRounds + "/" + _game.TotalRounds, x + 10f, 282f,
                new Color(236, 230, 214, 255), 0.95f);
            float roundsRatio = _game.TotalRounds > 0
                ? _game.ClearedRounds / (float) _game.TotalRounds
                : 0f;
            UiWidgets.ProgressBar(ui, x + 10f, 302f, w - 20f, 10f, roundsRatio, WithAlpha(accent, 255),
                _ruinsTheme, Math.Max(0, _game.TotalRounds - 1));

            const float exitY = 324f;
            ui.Text("EXIT", x + 10f, exitY + 5f, WithAlpha(accent, 255), 0.95f);
            Image keyIcon = GetImage(RuinsAssetCatalog.ItemIcons[3]);
            if (keyIcon != null)
            {
                ui.ImageRegion(keyIcon, x + 48f, exitY + 1f, 22f, 22f, 0f, 0f, keyIcon.Width, keyIcon.Height);
            }

            UiWidgets.Chip(ui, x + 78f, exitY, 72f, 26f, _game.ExitOpen ? "OPEN" : "SEALED", _ruinsTheme,
                _game.ExitOpen ? _ruinsTheme.Positive : _ruinsTheme.Negative, 0.9f);

            ui.Line(x + 8f, 360f, x + w - 8f, 360f, 1f, WithAlpha(accent, 110));
            DrawChipAuto(ui, x + 8f, 368f, "CONTROLS", accent, 0.9f, 24f, 108f);
            string[] controls =
            {
                "WASD MOVE", "J/SPACE SWORD", "K WHIRLWIND", "L DASH",
                "F/RMB BOLT", "H POTION", "E INTERACT", "ESC PAUSE"
            };
            for (int i = 0; i < controls.Length; i++)
            {
                ui.Text(controls[i], x + 10f, 398f + i * 16f, new Color(204, 192, 172, 255), 0.95f);
            }

            // Bestiary strip for the current dungeon's enemy pool.
            DrawChipAuto(ui, x + 8f, 536f, "BESTIARY", accent, 0.9f, 24f, 104f);
            RuinsEnemyKind[] pool = _game.Dungeon.EnemyPool;
            HashSet<RuinsEnemyKind> drawnKinds = new HashSet<RuinsEnemyKind>();
            int iconIndex = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!drawnKinds.Add(pool[i]))
                {
                    continue;
                }

                float ix = x + 10f + iconIndex * 25f;
                float iy = 568f;
                if (pool[i] == RuinsEnemyKind.Mushroom || pool[i] == RuinsEnemyKind.Boss)
                {
                    Image sheet = GetImage(RuinsAssetCatalog.MushroomSheet);
                    if (sheet != null)
                    {
                        Color tint = pool[i] == RuinsEnemyKind.Boss
                            ? new Color(255, 140, 156, 255)
                            : new Color(255, 255, 255, 255);
                        ui.ImageRegion(sheet, ix, iy, 22f, 22f, 0f, 0f, 16f, 16f, tint);
                    }
                }
                else
                {
                    Image icon = GetImage(RuinsAssetCatalog.EnemyIcon(pool[i]));
                    if (icon != null)
                    {
                        ui.ImageRegion(icon, ix, iy, 22f, 22f, 0f, 0f, icon.Width, icon.Height);
                    }
                    else
                    {
                        ui.Rect(ix + 3f, iy + 3f, 16f, 16f, WithAlpha(accent, 200));
                    }
                }

                iconIndex++;
            }
        }

        /// <summary>
        /// Draws the minimap room using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="room">The room</param>
        /// <param name="miniX">The mini</param>
        /// <param name="miniY">The mini</param>
        /// <param name="cell">The cell</param>
        /// <param name="color">The color</param>
        private void DrawMinimapRoom(UiBatch ui, RuinsRoom room, float miniX, float miniY, float cell, Color color)
        {
            if (room == null)
            {
                return;
            }

            ui.Rect(miniX + room.X * cell, miniY + room.Y * cell, room.Width * cell, room.Height * cell, color);
        }

        /// <summary>
        /// Draws the footer using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="accent">The accent</param>
        private void DrawFooter(UiBatch ui, Color accent)
        {
            RuinsEnemy boss = _game.Boss;
            if (boss != null && _game.Screen == RuinsScreen.Playing)
            {
                float panelX = 384f;
                float panelY = 660f;
                float panelW = 564f;
                float panelH = 44f;
                float barX = panelX + 18f;
                float barW = panelW - 36f;
                UiWidgets.Panel(ui, panelX, panelY, panelW, panelH, _ruinsTheme, false, false);
                ui.Outline(panelX, panelY, panelW, panelH, 2f, new Color(255, 96, 120, 220));
                ui.Text("RUIN WARDEN  -  PHASE " + boss.BossPhase, barX, panelY + 5f,
                    new Color(255, 204, 208, 255), 1.0f);
                ui.Text(boss.Health + "/" + boss.MaxHealth, panelX + panelW - 18f, panelY + 6f,
                    new Color(255, 232, 232, 255), 0.95f, UiTextAlign.Right);
                float ratio = boss.HealthRatio;
                Color fill = boss.BossPhase >= 3
                    ? new Color(255, 84, 96, 255)
                    : boss.BossPhase == 2
                        ? new Color(230, 108, 200, 255)
                        : new Color(190, 120, 255, 255);
                UiWidgets.ProgressBar(ui, barX, panelY + 24f, barW, 14f, ratio, fill, _ruinsTheme, 8);
                return;
            }

            string objective = _game.RoundActive
                ? "DEFEAT ALL ENEMIES - THE ROOM IS SEALED"
                : _game.ClearedRounds >= _game.TotalRounds
                    ? "FIND THE OPEN EXIT PORTAL AND DESCEND"
                    : "ENTER THE NEXT ENCOUNTER CHAMBER";
            UiWidgets.Panel(ui, 56f, 660f, 1220f, 44f, _ruinsTheme, false, false);
            ui.Rect(56f, 660f, 4f, 44f, WithAlpha(accent, 235));
            ui.Text(objective, 74f, 674f, new Color(238, 230, 214, 255), 1.05f);
            ui.Text("F1 GUIDE   F3 DEBUG OVERLAY   F11 FULLSCREEN",
                1260f, 676f, new Color(196, 180, 154, 255), 0.95f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the banner using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBanner(UiBatch ui)
        {
            if (_game.BannerTimer <= 0f || string.IsNullOrEmpty(_game.BannerText))
            {
                return;
            }

            float alpha = Math.Min(1f, _game.BannerTimer / 0.4f);
            UiWidgets.Panel(ui, 360f, 142f, 560f, 48f, _ruinsTheme, true, true);
            ui.Text(_game.BannerText, 640f, 158f, new Color(255, 244, 220, (int) (255f * alpha)), 1.2f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the debug overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDebugOverlay(UiBatch ui)
        {
            Color green = new Color(110, 255, 160, 220);
            Color yellow = new Color(255, 228, 120, 220);
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                RuinsObstacle obstacle = _game.Obstacles[i];
                ui.Outline(obstacle.X + _game.ShakeX, obstacle.Y + _game.ShakeY, obstacle.Width, obstacle.Height, 2f,
                    green);
            }

            RuinsDungeonMap map = _game.Map;
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                RuinsRoom room = map.Rooms[i];
                ui.Outline(room.WorldX + _game.ShakeX, room.WorldY + _game.ShakeY, room.WorldWidth, room.WorldHeight,
                    1.5f, new Color(120, 200, 255, 150));
                ui.Text("R" + i, room.WorldX + 6f, room.WorldY + 4f, new Color(160, 220, 255, 220), 0.9f);
            }

            ui.Outline(_game.PlayerX - RuinsGame.PlayerRadius + _game.ShakeX,
                _game.PlayerY - RuinsGame.PlayerRadius + _game.ShakeY,
                RuinsGame.PlayerRadius * 2f, RuinsGame.PlayerRadius * 2f, 2f, yellow);

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RuinsEnemy enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                ui.Outline(enemy.X - enemy.Radius + _game.ShakeX, enemy.Y - enemy.Radius + _game.ShakeY,
                    enemy.Radius * 2f, enemy.Radius * 2f, 1.5f, new Color(255, 110, 110, 220));
                ui.Text(enemy.Kind + ":" + enemy.State, enemy.X - 20f + _game.ShakeX,
                    enemy.Y - enemy.Radius - 16f + _game.ShakeY, new Color(255, 200, 200, 230), 0.85f,
                    UiTextAlign.Center);
            }

            for (int i = 0; i < _game.Shots.Count; i++)
            {
                RuinsShot shot = _game.Shots[i];
                ui.Outline(shot.X - shot.Radius + _game.ShakeX, shot.Y - shot.Radius + _game.ShakeY,
                    shot.Radius * 2f, shot.Radius * 2f, 1.5f,
                    shot.Hostile ? new Color(255, 120, 160, 220) : new Color(160, 240, 255, 220));
            }

            UiWidgets.Panel(ui, RuinsGame.BoardX + 8f, RuinsGame.BoardY + 8f, 430f, 68f, _ruinsTheme, false, false);
            ui.Outline(RuinsGame.BoardX + 8f, RuinsGame.BoardY + 8f, 430f, 68f, 1.5f,
                new Color(110, 255, 160, 200));
            ui.Text("DEBUG (F3)  Enemies " + _game.Enemies.Count + "  Shots " + _game.Shots.Count +
                    "  Particles " + _game.Effects.ParticleCount, RuinsGame.BoardX + 18f, RuinsGame.BoardY + 17f,
                new Color(170, 255, 200, 255), 0.95f);
            ui.Text("Player (" + (int) _game.PlayerX + "," + (int) _game.PlayerY + ")  Round " +
                    (_game.RoundActive ? "LOCKED" : "OPEN") + "  Exit " + (_game.ExitOpen ? "OPEN" : "SEALED"),
                RuinsGame.BoardX + 18f, RuinsGame.BoardY + 42f, new Color(220, 240, 220, 255), 0.9f);
        }

        /// <summary>
        /// Draws the small label using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        private void DrawSmallLabel(UiBatch ui, string text, float x, float y, Color color)
        {
            ui.Rect(x - 60f, y - 3f, 120f, 20f, new Color(8, 8, 14, 200));
            ui.Text(text, x, y, color, 0.95f, UiTextAlign.Center);
        }

        /// <summary>
        /// Enemies the accent color using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The color</returns>
        private static Color EnemyAccentColor(RuinsEnemyKind kind)
        {
            switch (kind)
            {
                case RuinsEnemyKind.Bat:
                    return new Color(170, 140, 255, 255);
                case RuinsEnemyKind.Eye:
                    return new Color(110, 220, 255, 255);
                case RuinsEnemyKind.Slime:
                    return new Color(104, 226, 196, 255);
                case RuinsEnemyKind.Boss:
                    return new Color(255, 92, 120, 255);
                default:
                    return new Color(255, 150, 120, 255);
            }
        }

        /// <summary>
        /// Adds the alpha using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color color, int alpha)
        {
            return new Color(color.R, color.G, color.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Scales the color using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="factor">The factor</param>
        /// <returns>The color</returns>
        private static Color ScaleColor(Color color, float factor)
        {
            int r = Math.Max(0, Math.Min(255, (int) (color.R * factor)));
            int g = Math.Max(0, Math.Min(255, (int) (color.G * factor)));
            int b = Math.Max(0, Math.Min(255, (int) (color.B * factor)));
            return new Color(r, g, b, color.A);
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int) seconds);
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString("00") + ":" + secs.ToString("00");
        }

        /// <summary>
        /// Draws the help overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelpOverlay(UiBatch ui)
        {
            Image background = _backgroundA ?? _backgroundB;
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight,
                    new Color(80, 82, 104, 255));
            }

            UiWidgets.ModalScrim(ui, RuinsGame.DesignWidth, RuinsGame.DesignHeight, 222, new Color(4, 3, 8, 255));
            UiWidgets.Panel(ui, 40f, 22f, 1200f, 676f, _ruinsTheme, false, true);

            ui.Text("INPUT GUIDE & ASSET CODEX", 640f, 34f, new Color(255, 224, 156, 255), 1.8f,
                UiTextAlign.Center);
            ui.Text("F1 / ESC CLOSE   •   EVERY EMBEDDED SPRITE AND SOUND IS PART OF THE SAMPLE PACK", 640f, 64f,
                new Color(204, 192, 170, 255), 0.95f, UiTextAlign.Center);
            ui.Line(68f, 86f, 1212f, 86f, 1f, new Color(255, 214, 128, 110));
            DrawLanguageChip(ui, 1212f, 34f);

            // Keyboard layout with every keycap glyph in the pack.
            DrawChipAuto(ui, 68f, 98f, "KEYBOARD", new Color(150, 226, 255, 255), 0.95f, 24f, 120f);
            DrawKeycapRow(ui, "0123456789", 68f, 132f, 30f, 5f);
            DrawKeycapRow(ui, "QWERTYUIOP", 68f, 168f, 30f, 5f);
            DrawKeycapRow(ui, "ASDFHJKL", 68f, 204f, 30f, 5f);
            DrawKeycapRow(ui, "ZXCVBNM", 68f, 240f, 30f, 5f);
            DrawKeycapRow(ui, new[] { "Alt", "Ctrl", "Space", "Enter", "Esc", "Tab" }, 68f, 276f, 30f, 5f);

            // Both supported controller face layouts.
            DrawChipAuto(ui, 68f, 316f, "XBOX CONTROLLER", new Color(170, 255, 190, 255), 0.95f, 24f, 190f);
            DrawIconGrid(ui, RuinsAssetCatalog.XboxButtons, 68f, 346f, 26f, 4f, 8);
            DrawChipAuto(ui, 68f, 410f, "PLAYSTATION CONTROLLER", new Color(170, 255, 190, 255), 0.95f, 24f, 230f);
            DrawIconGrid(ui, RuinsAssetCatalog.PlayStationButtons, 68f, 440f, 26f, 4f, 8);

            ui.Text("WASD MOVE   J/SPACE SWORD   K WHIRLWIND   L DASH", 68f, 510f,
                new Color(230, 222, 204, 255), 0.95f);
            ui.Text("F/RMB ARC BOLT   H POTION   E INTERACT   ESC PAUSE", 68f, 530f,
                new Color(230, 222, 204, 255), 0.95f);
            ui.Text("F1 GUIDE   F3 DEBUG OVERLAY   F11 FULLSCREEN", 68f, 550f,
                new Color(230, 222, 204, 255), 0.95f);

            ui.Line(624f, 98f, 624f, 494f, 1f, new Color(255, 214, 128, 85));

            // Character roster.
            DrawChipAuto(ui, 648f, 98f, "CHAMPIONS", new Color(255, 200, 132, 255), 0.95f, 24f, 122f);
            DrawIconGrid(ui, RuinsAssetCatalog.HeroPortraits, 648f, 128f, 40f, 4f, 11);

            // Item and inventory icons.
            DrawChipAuto(ui, 648f, 180f, "ITEMS & INVENTORY", new Color(255, 200, 132, 255), 0.95f, 24f, 190f);
            DrawIconGrid(ui, RuinsAssetCatalog.ItemIcons, 648f, 210f, 36f, 4f, 8);
            Image backpack = GetImage("Sprites/Icons/UI/Backpack.bmp");
            if (backpack != null)
            {
                ui.ImageRegion(backpack, 978f, 210f, 36f, 36f, 0f, 0f, backpack.Width, backpack.Height);
            }

            // Enemy bestiary icons.
            DrawChipAuto(ui, 648f, 258f, "BESTIARY", new Color(255, 200, 132, 255), 0.95f, 24f, 112f);
            DrawIconGrid(ui, RuinsAssetCatalog.EnemyIcons, 648f, 288f, 36f, 4f, 7);

            // Pickups and legacy banner flags.
            DrawChipAuto(ui, 648f, 336f, "PICKUPS & BANNERS", new Color(255, 200, 132, 255), 0.95f, 24f, 190f);
            DrawIconGrid(ui, RuinsAssetCatalog.ItemSprites, 648f, 366f, 34f, 4f, 7);
            DrawIconGrid(ui, RuinsAssetCatalog.Flags, 648f + 7f * 38f + 10f, 366f, 34f, 4f, 3);

            // Legacy bitmap font atlas and default box tile.
            DrawChipAuto(ui, 648f, 412f, "LEGACY FONT ATLAS & DEFAULT TILE", new Color(255, 200, 132, 255), 0.95f,
                24f, 290f);
            Image font = GetImage(RuinsAssetCatalog.FontAtlas);
            if (font != null)
            {
                ui.ImageRegion(font, 648f, 442f, 330f, 48f, 0f, 0f, font.Width, font.Height,
                    new Color(255, 255, 255, 245));
            }

            Image box = GetImage(RuinsAssetCatalog.DefaultBox);
            if (box != null)
            {
                ui.ImageRegion(box, 1000f, 438f, 54f, 54f, 0f, 0f, box.Width, box.Height);
            }

            ui.Text("PROCEDURAL DUNGEONS: ALIS EXTENSION MATH / PROCEDURAL DUNGEON", 640f, 598f,
                new Color(170, 255, 190, 245), 0.95f, UiTextAlign.Center);
            ui.Text("232 SPRITE/TILE/UI RESOURCES  •  16 WAV CUES & LOOPS", 640f, 620f,
                new Color(204, 192, 170, 245), 0.95f, UiTextAlign.Center);
            ui.Text("F1 OR ESC TO RETURN", 640f, 658f, new Color(255, 224, 156, 245), 1.0f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the keycap row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="tokens">The tokens</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="spacing">The spacing</param>
        private void DrawKeycapRow(UiBatch ui, string tokens, float x, float y, float size, float spacing)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string path = "Sprites/Buttons/Computer/Keycode_" + tokens[i] + ".bmp";
                DrawIconAt(ui, path, x + i * (size + spacing), y, size, size);
            }
        }

        /// <summary>
        /// Draws the keycap row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="tokens">The tokens</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="spacing">The spacing</param>
        private void DrawKeycapRow(UiBatch ui, string[] tokens, float x, float y, float size, float spacing)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string path = "Sprites/Buttons/Computer/Keycode_" + tokens[i] + ".bmp";
                DrawIconAt(ui, path, x + i * (size + spacing), y, size, size);
            }
        }

        /// <summary>
        /// Draws the icon grid using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resources">The resources</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="spacing">The spacing</param>
        /// <param name="columns">The columns</param>
        private void DrawIconGrid(UiBatch ui, string[] resources, float x, float y, float size, float spacing,
            int columns)
        {
            for (int i = 0; i < resources.Length; i++)
            {
                int col = i % columns;
                int row = i / columns;
                DrawIconAt(ui, resources[i], x + col * (size + spacing), y + row * (size + spacing), size, size);
            }
        }

        /// <summary>
        /// Draws the icon at using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private void DrawIconAt(UiBatch ui, string resource, float x, float y, float width, float height)
        {
            Image image = GetImage(resource);
            if (image != null)
            {
                float drawWidth = image.Width <= 8 && image.Height <= 8 && width > 24f ? 20f : width;
                float drawHeight = image.Width <= 8 && image.Height <= 8 && height > 24f ? 20f : height;
                float drawX = x + (width - drawWidth) * 0.5f;
                float drawY = y + (height - drawHeight) * 0.5f;
                ui.ImageRegion(image, drawX, drawY, drawWidth, drawHeight, 0f, 0f, image.Width, image.Height);
            }
            else
            {
                ui.Rect(x + 3f, y + 3f, width - 6f, height - 6f, new Color(90, 100, 120, 200));
            }
        }

        /// <summary>
        /// Draws the centered sheet using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sheet">The sheet</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="frameCols">The frame cols</param>
        /// <param name="frameRows">The frame rows</param>
        /// <param name="frameIndex">The frame index</param>
        /// <param name="tint">The tint</param>
        /// <param name="rotationDegrees">The rotation degrees</param>
        private static void DrawCenteredSheet(UiBatch ui, Image sheet, float centerX, float centerY, float width,
            float height, int frameCols, int frameRows, int frameIndex, Color tint, float rotationDegrees = 0f)
        {
            if (sheet == null)
            {
                return;
            }

            float sw = sheet.Width / (float) Math.Max(1, frameCols);
            float sh = sheet.Height / (float) Math.Max(1, frameRows);
            int total = frameCols * frameRows;
            int idx = ((frameIndex % total) + total) % total;
            float sx = (idx % frameCols) * sw;
            float sy = (idx / frameCols) * sh;
            ui.ImageRegion(sheet, centerX - width * 0.5f, centerY - height * 0.5f, width, height, sx, sy, sw, sh, tint,
                rotationDegrees);
        }
    }
}
