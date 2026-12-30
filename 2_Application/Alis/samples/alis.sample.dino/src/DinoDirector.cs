// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:DinoDirector.cs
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
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Dino
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Dino endless-runner sample.
    /// </summary>
    public sealed class DinoDirector : ImmediateModeGame
    {
        /// <summary>
        /// The dino game
        /// </summary>
        private readonly DinoGame _game = new DinoGame();
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _dinoRun = new Image[4];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _dinoDuck = new Image[2];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _birdFrames = new Image[2];
        /// <summary>
        /// The dust puff
        /// </summary>
        private readonly List<DustPuff> _dust = new List<DustPuff>();
        /// <summary>Coloured impact, sparkle and feather particles.</summary>
        private readonly List<DinoParticle> _particles = new List<DinoParticle>();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The dino jump
        /// </summary>
        private Image _dinoJump;
        /// <summary>
        /// The dino hit
        /// </summary>
        private Image _dinoHit;
        /// <summary>
        /// The cactus single
        /// </summary>
        private Image _cactusSingle;
        /// <summary>
        /// The cactus double
        /// </summary>
        private Image _cactusDouble;
        /// <summary>
        /// The cactus cluster
        /// </summary>
        private Image _cactusCluster;
        /// <summary>
        /// The cloud large
        /// </summary>
        private Image _cloudLarge;
        /// <summary>
        /// The cloud small
        /// </summary>
        private Image _cloudSmall;
        /// <summary>
        /// The sun
        /// </summary>
        private Image _sun;
        /// <summary>
        /// The ground tile
        /// </summary>
        private Image _groundTile;
        /// <summary>
        /// The desert background
        /// </summary>
        private Image _desertBackground;
        /// <summary>
        /// The dust sprite
        /// </summary>
        private Image _dustSprite;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The ground scroll
        /// </summary>
        private float _groundScroll;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
        /// <summary>
        /// The dust timer
        /// </summary>
        private float _dustTimer;
        /// <summary>
        /// The was grounded
        /// </summary>
        private bool _wasGrounded = true;
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0xD1A0F00Du;
        /// <summary>Remaining screen hit flash.</summary>
        private float _hitFlash;
        /// <summary>Remaining golden score flash.</summary>
        private float _milestoneFlash;
        /// <summary>Last speed tier for speed-up feedback.</summary>
        private int _lastSpeedTier;
        /// <summary>Score popup animation timer.</summary>
        private float _scorePopupTime;
        /// <summary>Score popup text.</summary>
        private string _scorePopupText = string.Empty;
        /// <summary>Center X shared by all menus.</summary>
        private const float MenuCenterX = 640f;
        /// <summary>Top Y of the main menu panel.</summary>
        private const float MainMenuTopY = 470f;
        /// <summary>Top Y of the pause menu panel.</summary>
        private const float PauseMenuTopY = 320f;
        /// <summary>Top Y of the game-over menu panel.</summary>
        private const float GameOverMenuTopY = 360f;
        /// <summary>Left X of the main-menu volume panel.</summary>
        private const float VolumePanelX = 420f;
        /// <summary>Top Y of the main-menu volume panel.</summary>
        private const float VolumePanelY = 356f;
        /// <summary>Width of the main-menu volume panel.</summary>
        private const float VolumePanelWidth = 440f;
        /// <summary>Height of the main-menu volume panel.</summary>
        private const float VolumePanelHeight = 74f;
        /// <summary>Left X of the volume slider.</summary>
        private const float VolumeSliderX = 444f;
        /// <summary>Top Y of the volume slider.</summary>
        private const float VolumeSliderY = 374f;
        /// <summary>Width of the volume slider.</summary>
        private const float VolumeSliderWidth = 392f;
        /// <summary>Text scale used by the volume slider.</summary>
        private const float VolumeSliderScale = 1.1f;
        /// <summary>Current music volume percentage.</summary>
        private float _volume = 45f;
        /// <summary>Whether the pointer is currently dragging the volume slider.</summary>
        private bool _volumeDragging;
        /// <summary>Custom warm desert widget theme for this sample.</summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>Creates the sample widget theme with its own warm palette and beveled silhouette.</summary>
        /// <returns>The configured theme.</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.Beveled,
                PanelFill = new Color(250, 242, 224, 255),
                PanelRaised = new Color(238, 224, 196, 255),
                Border = new Color(152, 104, 58, 255),
                BorderBright = new Color(206, 116, 42, 255),
                Accent = new Color(206, 116, 42, 255),
                AccentSoft = new Color(74, 140, 98, 255),
                ButtonFill = new Color(242, 228, 202, 255),
                ButtonHover = new Color(252, 238, 214, 255),
                ButtonSelected = new Color(255, 214, 144, 255),
                ButtonDisabled = new Color(222, 212, 192, 255),
                Text = new Color(54, 44, 34, 255),
                MutedText = new Color(110, 92, 74, 255),
                SelectedText = new Color(44, 30, 18, 255),
                Track = new Color(214, 196, 168, 255),
                Positive = new Color(62, 146, 90, 255),
                Negative = new Color(202, 74, 60, 255)
            };
        }

        /// <summary>
        /// The dino particle class
        /// </summary>
        private sealed class DinoParticle
        {
            /// <summary>
            /// Gets or sets the value of the x
            /// </summary>
            public float X { get; set; }
            /// <summary>
            /// Gets or sets the value of the y
            /// </summary>
            public float Y { get; set; }
            /// <summary>
            /// Gets or sets the value of the vx
            /// </summary>
            public float Vx { get; set; }
            /// <summary>
            /// Gets or sets the value of the vy
            /// </summary>
            public float Vy { get; set; }
            /// <summary>
            /// Gets or sets the value of the age
            /// </summary>
            public float Age { get; set; }
            /// <summary>
            /// Gets or sets the value of the duration
            /// </summary>
            public float Duration { get; set; }
            /// <summary>
            /// Gets or sets the value of the size
            /// </summary>
            public float Size { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation
            /// </summary>
            public float Rotation { get; set; }
            /// <summary>
            /// Gets or sets the value of the rotation speed
            /// </summary>
            public float RotationSpeed { get; set; }
            /// <summary>
            /// Gets or sets the value of the color
            /// </summary>
            public Color Color { get; set; }
            /// <summary>
            /// Gets or sets the value of the feather
            /// </summary>
            public bool Feather { get; set; }
        }

        /// <summary>
        /// The dust puff class
        /// </summary>
        private sealed class DustPuff
        {
            /// <summary>
            /// Gets or sets the value of the x
            /// </summary>
            public float X { get; set; }
            /// <summary>
            /// Gets or sets the value of the y
            /// </summary>
            public float Y { get; set; }
            /// <summary>
            /// Gets or sets the value of the vx
            /// </summary>
            public float Vx { get; set; }
            /// <summary>
            /// Gets or sets the value of the vy
            /// </summary>
            public float Vy { get; set; }
            /// <summary>
            /// Gets or sets the value of the age
            /// </summary>
            public float Age { get; set; }
            /// <summary>
            /// Gets or sets the value of the duration
            /// </summary>
            public float Duration { get; set; }
            /// <summary>
            /// Gets or sets the value of the size
            /// </summary>
            public float Size { get; set; }
        }

        /// <summary>
        /// Adds the alpha using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(int r, int g, int b, byte alpha) => new Color(r, g, b, (int) alpha);

        /// <summary>Gets the pure game simulation.</summary>
        public DinoGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static DinoDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads the Dino sprites, backdrop and soundtrack.</summary>
        protected override void OnGameStart()
        {
            for (int i = 0; i < _dinoRun.Length; i++)
            {
                _dinoRun[i] = TryLoadImage("dino_run_" + i + ".bmp");
            }

            for (int i = 0; i < _dinoDuck.Length; i++)
            {
                _dinoDuck[i] = TryLoadImage("dino_duck_" + i + ".bmp");
            }

            for (int i = 0; i < _birdFrames.Length; i++)
            {
                _birdFrames[i] = TryLoadImage("bird_" + i + ".bmp");
            }

            _dinoJump = TryLoadImage("dino_jump.bmp");
            _dinoHit = TryLoadImage("dino_hit.bmp");
            _cactusSingle = TryLoadImage("cactus_single.bmp");
            _cactusDouble = TryLoadImage("cactus_double.bmp");
            _cactusCluster = TryLoadImage("cactus_cluster.bmp");
            _cloudLarge = TryLoadImage("cloud_0.bmp");
            _cloudSmall = TryLoadImage("cloud_1.bmp");
            _sun = TryLoadImage("sun.bmp");
            _groundTile = TryLoadImage("ground_tile.bmp");
            _desertBackground = TryLoadImage("bg_desert.bmp");
            _dustSprite = TryLoadImage("fx_dust.bmp");
            _icon = TryLoadImage("app.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, _volume);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation, animation timing, dust and menu pointer input.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            float scrollSpeed = _game.Screen == DinoScreen.Playing ? _game.Speed : 72f;
            _groundScroll += scrollSpeed * deltaTime;
            UpdateVolumePointer();
            HandlePointer();
            bool beforeGrounded = _wasGrounded;
            DinoScreen beforeScreen = _game.Screen;
            bool beforeDucking = _game.IsDucking;
            _game.Update(deltaTime);
            if (_game.Screen == DinoScreen.Playing)
            {
                if (beforeGrounded && !_game.IsGrounded)
                {
                    SpawnDustBurst(DinoGame.DinoX + 34f, _game.DinoY - 2f, 5, 0.9f);
                    SpawnDustBurst(DinoGame.DinoX - 2f, _game.DinoY - 2f, 3, 0.68f);
                    _dustTimer = 0.16f;
                }
                else if (!beforeGrounded && _game.IsGrounded)
                {
                    SpawnDustBurst(DinoGame.DinoX + 10f, _game.DinoY - 2f, 8, 1.25f);
                    SpawnSandBurst(DinoGame.DinoX + 24f, DinoGame.GroundY - 4f, 8, 1.1f);
                }

                if (_game.IsDucking && !beforeDucking)
                {
                    SpawnDustBurst(DinoGame.DinoX + 30f, _game.DinoY - 2f, 3, 0.72f);
                }

                if (_game.IsGrounded && !_game.IsDucking)
                {
                    _dustTimer -= deltaTime;
                    if (_dustTimer <= 0f)
                    {
                        _dustTimer += 0.17f;
                        SpawnDustBurst(DinoGame.DinoX - 2f, _game.DinoY - 3f, 1, 0.58f);
                    }
                }
                else
                {
                    _dustTimer = 0f;
                }
            }
            else if (beforeScreen == DinoScreen.Playing && _game.Screen == DinoScreen.GameOver)
            {
                SpawnDustBurst(DinoGame.DinoX + 22f, _game.DinoY - 4f, 10, 1.3f);
            }

            HandleGameEvent(_game.LastEvent);
            int speedTier = (int) (_game.Speed - DinoGame.BaseSpeed) / 80;
            if (_game.Screen == DinoScreen.Playing && speedTier > _lastSpeedTier)
            {
                _lastSpeedTier = speedTier;
                PlaySound("sfx_speedup.wav", 42f);
                SpawnSparkBurst(DinoGame.DinoX + DinoGame.DinoWidth * 0.5f, _game.DinoY - 70f, 6,
                    new Color(255, 218, 120, 255), 0.8f);
            }

            _wasGrounded = _game.IsGrounded;
            UpdateDust(deltaTime);
            UpdateParticles(deltaTime);
            if (_hitFlash > 0f)
            {
                _hitFlash = Math.Max(0f, _hitFlash - deltaTime);
            }

            if (_milestoneFlash > 0f)
            {
                _milestoneFlash = Math.Max(0f, _milestoneFlash - deltaTime);
            }

            if (_scorePopupTime > 0f)
            {
                _scorePopupTime = Math.Max(0f, _scorePopupTime - deltaTime);
            }
        }

        /// <summary>Handles keyboard controls for jumping, ducking and menus.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.SetDucking(true);
            }

            switch (_game.Screen)
            {
                case DinoScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case DinoScreen.Playing:
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        if (_game.Jump())
                        {
                            PlaySound("sfx_jump.wav", 60f);
                        }
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case DinoScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case DinoScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps ducking state while the key is held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.SetDucking(true);
            }
        }

        /// <summary>Releases ducking state.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.SetDucking(false);
            }
        }

        /// <summary>Stops soundtrack playback on exit.</summary>
        protected override void OnGameExit()
        {
            try
            {
                _music.Stop();
            }
            catch (Exception)
            {
            }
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
            if (item == "Play")
            {
                StartRun();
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
            }
            else if (item == "Restart")
            {
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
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
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Starts the run
        /// </summary>
        private void StartRun()
        {
            _game.StartGame();
            _dust.Clear();
            _dustTimer = 0f;
            _wasGrounded = true;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            _dust.Clear();
            _dustTimer = 0f;
            _wasGrounded = true;
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == DinoScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, MainMenuTopY, ActivateMainMenu);
            }
            else if (_game.Screen == DinoScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, PauseMenuTopY, ActivatePauseMenu);
            }
            else if (_game.Screen == DinoScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, GameOverMenuTopY, ActivateGameOverMenu);
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="activate">The activate</param>
        private static void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, MenuCenterX, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>Updates the main-menu volume slider from pointer press and drag input.</summary>
        private void UpdateVolumePointer()
        {
            if (Context == null || _game.Screen != DinoScreen.Menu)
            {
                _volumeDragging = false;
                return;
            }

            float trackY = VolumeSliderY + BitmapFont.LineHeight * VolumeSliderScale + 8f;
            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            bool inside = point.X >= VolumeSliderX - 12f && point.X <= VolumeSliderX + VolumeSliderWidth + 12f &&
                          point.Y >= VolumeSliderY - 6f && point.Y <= trackY + 20f;
            if (Context.Pointer.WasPressed(PointerButton.Left) && inside)
            {
                _volumeDragging = true;
            }

            if (!_volumeDragging)
            {
                return;
            }

            if (!Context.Pointer.IsDown(PointerButton.Left))
            {
                _volumeDragging = false;
                return;
            }

            float normalized = Math.Max(0f, Math.Min(1f, (point.X - VolumeSliderX) / VolumeSliderWidth));
            _volume = normalized * 100f;
            _music.Volume = _volume;
        }

        /// <summary>Draws the main-menu volume panel and themed slider.</summary>
        /// <param name="ui">Target batch.</param>
        private void DrawVolumeSlider(UiBatch ui)
        {
            UiWidgets.Panel(ui, VolumePanelX, VolumePanelY, VolumePanelWidth, VolumePanelHeight, Theme,
                _volumeDragging, false);
            float normalized = Math.Max(0f, Math.Min(1f, _volume / 100f));
            int percent = (int) Math.Round(normalized * 100f);
            UiWidgets.Slider(ui, VolumeSliderX, VolumeSliderY, VolumeSliderWidth, "VOLUME", normalized,
                percent + "%", Theme, _volumeDragging, VolumeSliderScale);
        }

        /// <summary>Draws a themed menu panel with buttons aligned to UiMenu hit rectangles.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="menu">Menu model.</param>
        /// <param name="centerX">Panel center X.</param>
        /// <param name="topY">Panel top Y.</param>
        /// <param name="title">Localized panel title.</param>
        /// <param name="hasPointer">Whether pointer coordinates are valid.</param>
        /// <param name="pointer">Logical pointer coordinates.</param>
        private static void DrawMenuPanel(UiBatch ui, UiMenu menu, float centerX, float topY, string title,
            bool hasPointer, Vector2F pointer)
        {
            float panelHeight = menu.GetPanelHeight();
            float width = UiMenu.DefaultWidth;
            UiWidgets.Panel(ui, centerX - width * 0.5f, topY, width, panelHeight, Theme, true, true);
            const float titleScale = 1.8f;
            ui.Text(title, centerX, topY + (UiMenu.DefaultTitleHeight - BitmapFont.LineHeight * titleScale) * 0.5f,
                Theme.BorderBright, titleScale, UiTextAlign.Center);
            ui.Rect(centerX - 36f, topY + UiMenu.DefaultTitleHeight - 12f, 72f, 2f, Theme.AccentSoft);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY);
                bool selected = menu.SelectedIndex == i;
                bool hovered = hasPointer && pointer.X >= rect.X && pointer.X <= rect.X + rect.Width &&
                               pointer.Y >= rect.Y && pointer.Y <= rect.Y + rect.Height;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected,
                    hovered && !selected, Theme, 1.8f);
            }
        }

        /// <summary>Draws compact score chips below a modal panel for the active run.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="y">Top Y.</param>
        private void DrawModalStats(UiBatch ui, float y)
        {
            UiWidgets.Chip(ui, 422f, y, 204f, 38f, "SCORE " + _game.Score, Theme, null, 1.15f);
            UiWidgets.Chip(ui, 642f, y, 216f, 38f, "BEST " + _game.BestScore, Theme, Theme.AccentSoft, 1.15f);
        }

        /// <summary>
        /// Handles the game event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void HandleGameEvent(DinoEvent gameEvent)
        {
            if (gameEvent == DinoEvent.Land)
            {
                PlaySound("sfx_land.wav", 46f);
            }
            else if (gameEvent == DinoEvent.ScoreMilestone)
            {
                _milestoneFlash = 0.38f;
                _scorePopupTime = 0.75f;
                _scorePopupText = "+" + _game.LastEventValue;
                PlaySound("sfx_score.wav", 65f);
                SpawnSparkBurst(_game.LastEventX, _game.LastEventY, 10, new Color(255, 214, 96, 255), 1f);
            }
            else if (gameEvent == DinoEvent.Hit)
            {
                _hitFlash = 0.32f;
                _scorePopupTime = 0f;
                PlaySound("sfx_hit.wav", 82f);
                SpawnSparkBurst(_game.LastEventX, _game.LastEventY, 16, new Color(255, 108, 82, 255), 1.45f);
                SpawnFeatherBurst(_game.LastEventX, _game.LastEventY, 6);
            }
        }

        /// <summary>
        /// Spawns the sand burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="scale">The scale</param>
        private void SpawnSandBurst(float x, float y, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float vx = 30f + NextVisual() * 120f * scale;
                _particles.Add(new DinoParticle
                {
                    X = x + (NextVisual() - 0.5f) * 18f,
                    Y = y - NextVisual() * 5f,
                    Vx = vx,
                    Vy = -20f - NextVisual() * 80f * scale,
                    Size = 4f + NextVisual() * 5f,
                    Duration = 0.35f + NextVisual() * 0.25f,
                    Color = new Color(210, 174, 126, 255)
                });
            }
        }

        /// <summary>
        /// Spawns the spark burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void SpawnSparkBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (55f + NextVisual() * 130f) * scale;
                _particles.Add(new DinoParticle
                {
                    X = x + (NextVisual() - 0.5f) * 36f,
                    Y = y + (NextVisual() - 0.5f) * 28f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed - 18f,
                    Size = 7f + NextVisual() * 8f,
                    Duration = 0.32f + NextVisual() * 0.28f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -220f + NextVisual() * 440f,
                    Color = color
                });
            }
        }

        /// <summary>
        /// Spawns the feather burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        private void SpawnFeatherBurst(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _particles.Add(new DinoParticle
                {
                    X = x + (NextVisual() - 0.5f) * 40f,
                    Y = y + (NextVisual() - 0.5f) * 30f,
                    Vx = 40f + NextVisual() * 150f,
                    Vy = -80f - NextVisual() * 90f,
                    Size = 8f + NextVisual() * 7f,
                    Duration = 0.75f + NextVisual() * 0.4f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -360f + NextVisual() * 720f,
                    Color = new Color(255, 244, 218, 245),
                    Feather = true
                });
            }
        }

        /// <summary>
        /// Updates the particles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                DinoParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vy += (particle.Feather ? 155f : 260f) * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 1.4f);
                particle.Rotation += particle.RotationSpeed * deltaTime;
                if (particle.Age >= particle.Duration)
                {
                    _particles.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                DinoParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                float size = particle.Size * (1f - t * 0.45f);
                Color color = new Color(particle.Color.R, particle.Color.G, particle.Color.B, alpha);
                if (particle.Feather)
                {
                    float radians = particle.Rotation * (float) Math.PI / 180f;
                    float dx = (float) Math.Cos(radians) * size;
                    float dy = (float) Math.Sin(radians) * size * 0.55f;
                    ui.Line(particle.X - dx, particle.Y - dy, particle.X + dx, particle.Y + dy, 3f, color);
                }
                else
                {
                    ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
                }
            }
        }

        /// <summary>
        /// Spawns the dust burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="scale">The scale</param>
        private void SpawnDustBurst(float x, float y, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                _dust.Add(new DustPuff
                {
                    X = x + (NextVisual() - 0.5f) * 24f,
                    Y = y - NextVisual() * 8f,
                    Vx = -24f - NextVisual() * 72f * scale,
                    Vy = -18f - NextVisual() * 46f * scale,
                    Size = (10f + NextVisual() * 10f) * scale,
                    Duration = 0.34f + NextVisual() * 0.26f
                });
            }
        }

        /// <summary>
        /// Updates the dust using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateDust(float deltaTime)
        {
            for (int i = _dust.Count - 1; i >= 0; i--)
            {
                DustPuff puff = _dust[i];
                puff.Age += deltaTime;
                puff.X += puff.Vx * deltaTime;
                puff.Y += puff.Vy * deltaTime;
                puff.Vy += 24f * deltaTime;
                if (puff.Age >= puff.Duration)
                {
                    _dust.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Nexts the visual
        /// </summary>
        /// <returns>The float</returns>
        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>
        /// Mods the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="span">The span</param>
        /// <returns>The float</returns>
        private static float Mod(float value, float span)
        {
            float result = value % span;
            return result < 0f ? result + span : result;
        }

        /// <summary>Draws the desert runner scene and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            Vector2F pointer = default;
            bool hasPointer = Context != null && Context.Pointer.HasData;
            if (hasPointer)
            {
                pointer = viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            }

            DrawBackground(ui);
            DrawSky(ui);
            DrawGround(ui);
            if (_game.Screen == DinoScreen.Menu)
            {
                DrawMenu(ui, hasPointer, pointer);
                return;
            }

            DrawDust(ui);
            DrawObstacles(ui);
            DrawDino(ui);
            DrawParticles(ui);
            bool modal = _game.Screen == DinoScreen.Paused || _game.Screen == DinoScreen.GameOver;
            if (!modal)
            {
                DrawHud(ui);
            }

            if (_milestoneFlash > 0f)
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight,
                    new Color(255, 222, 120, (int) Math.Min(45f, _milestoneFlash * 120f)));
            }

            if (!modal && _scorePopupTime > 0f)
            {
                float alpha = Math.Min(1f, _scorePopupTime * 2.2f);
                float y = 92f - (0.75f - _scorePopupTime) * 34f;
                ui.Text(_scorePopupText, DinoGame.DinoX + DinoGame.DinoWidth + 24f, y,
                    new Color(178, 124, 34, (int) (255 * alpha)), 1.35f);
            }

            if (_hitFlash > 0f)
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight,
                    new Color(255, 72, 64, (int) Math.Min(120f, _hitFlash * 360f)));
            }

            if (_game.Screen == DinoScreen.Paused)
            {
                DrawOverlay(ui, 200);
                DrawMenuPanel(ui, _game.PauseMenu, MenuCenterX, PauseMenuTopY, "PAUSED", hasPointer, pointer);
                DrawModalStats(ui, 532f);
            }
            else if (_game.Screen == DinoScreen.GameOver)
            {
                DrawOverlay(ui, 205);
                DrawMenuPanel(ui, _game.GameOverMenu, MenuCenterX, GameOverMenuTopY, "GAME OVER",
                    hasPointer, pointer);
                DrawModalStats(ui, 572f);
            }
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBackground(UiBatch ui)
        {
            if (_desertBackground != null)
            {
                ui.BackgroundImage(_desertBackground, 0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(250, 242, 222, 255));
            }
        }

        /// <summary>
        /// Draws the sky using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSky(UiBatch ui)
        {
            if (_sun != null)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 1.5f);
                byte alpha = (byte) (205 + 35 * pulse);
                ui.Image(_sun, 1078f, 46f, 116f, 116f, WithAlpha(255, 255, 255, alpha), _visualTime * 5f);
            }

            float drift = _groundScroll * 0.08f;
            float span = DinoGame.DesignWidth + 360f;
            if (_cloudLarge != null)
            {
                float x = Mod(110f - drift, span) - 180f;
                ui.Image(_cloudLarge, x, 104f, 200f, 80f, new Color(255, 255, 255, 245));
            }

            if (_cloudSmall != null)
            {
                float x = Mod(760f - drift * 0.72f, span) - 180f;
                ui.Image(_cloudSmall, x, 164f, 158f, 66f, new Color(255, 255, 255, 230));
                float x2 = Mod(430f - drift * 1.18f, span) - 150f;
                ui.Image(_cloudSmall, x2, 54f, 118f, 49f, new Color(255, 255, 255, 210));
            }
        }

        /// <summary>
        /// Draws the ground using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGround(UiBatch ui)
        {
            ui.Rect(0f, DinoGame.GroundY, DinoGame.DesignWidth, DinoGame.DesignHeight - DinoGame.GroundY,
                new Color(222, 193, 151, 255));
            if (_groundTile != null)
            {
                const float tileWidth = 80f;
                float scroll = _groundScroll % tileWidth;
                for (float x = -scroll; x < DinoGame.DesignWidth; x += tileWidth)
                {
                    ui.Image(_groundTile, x, DinoGame.GroundY, tileWidth, 40f);
                }
            }
            else
            {
                ui.Rect(0f, DinoGame.GroundY, DinoGame.DesignWidth, 6f, new Color(157, 119, 81, 255));
                float scroll = _groundScroll % 80f;
                for (float x = -scroll; x < DinoGame.DesignWidth; x += 80f)
                {
                    ui.Line(x, DinoGame.GroundY + 28f, x + 28f, DinoGame.GroundY + 28f, 3f,
                        new Color(180, 145, 105, 255));
                }
            }
        }

        /// <summary>
        /// Draws the menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="hasPointer">Whether pointer coordinates are valid.</param>
        /// <param name="pointer">Logical pointer coordinates.</param>
        private void DrawMenu(UiBatch ui, bool hasPointer, Vector2F pointer)
        {
            if (_cactusDouble != null)
            {
                ui.Image(_cactusDouble, 246f, DinoGame.GroundY - 58f, 54f, 58f);
            }

            if (_cactusCluster != null)
            {
                ui.Image(_cactusCluster, 976f, DinoGame.GroundY - 58f, 76f, 58f);
            }

            Image bird = _birdFrames[((int) (_visualTime * 7f)) & 1];
            if (bird != null)
            {
                float bob = (float) Math.Sin(_visualTime * 2.4f) * 6f;
                ui.Image(bird, 892f, 286f + bob, 90f, 51f);
            }

            Image hero = _dinoRun[((int) (_visualTime * 9f)) & 3];
            if (hero != null)
            {
                ui.Image(hero, 578f, 58f, 124f, 132f);
            }
            else if (_icon != null)
            {
                ui.Image(_icon, 578f, 68f, 124f, 124f);
            }
            else if (_dinoJump != null)
            {
                ui.Image(_dinoJump, 578f, 58f, 124f, 132f);
            }

            ui.Text("DINO RUN", MenuCenterX, 220f, new Color(54, 44, 34, 255), 4f, UiTextAlign.Center);
            ui.Rect(488f, 286f, 304f, 3f, new Color(206, 116, 42, 180));
            ui.Text("Jump the cacti, duck the birds", MenuCenterX, 302f, new Color(86, 74, 60, 255),
                1.35f, UiTextAlign.Center);
            UiWidgets.Panel(ui, 1040f, 16f, 216f, 44f, Theme, false, false);
            ui.Text("BEST " + _game.BestScore, 1236f, 28f, Theme.BorderBright, 1.35f, UiTextAlign.Right);
            DrawVolumeSlider(ui);
            DrawMenuPanel(ui, _game.MainMenu, MenuCenterX, MainMenuTopY, "MAIN MENU", hasPointer, pointer);
            UiWidgets.Panel(ui, 280f, 676f, 720f, 36f, Theme, false, false);
            ui.Text("SPACE / UP JUMP  •  DOWN DUCK  •  ESC PAUSE", MenuCenterX, 686f, Theme.MutedText,
                1.12f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the dust using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDust(UiBatch ui)
        {
            for (int i = 0; i < _dust.Count; i++)
            {
                DustPuff puff = _dust[i];
                float t = Math.Max(0f, Math.Min(1f, puff.Age / Math.Max(0.001f, puff.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (210f * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                float size = puff.Size * (0.72f + t * 0.65f);
                if (_dustSprite != null)
                {
                    ui.Image(_dustSprite, puff.X - size * 0.5f, puff.Y - size * 0.5f, size, size,
                        WithAlpha(255, 247, 228, alpha));
                }
                else
                {
                    ui.Rect(puff.X - size * 0.5f, puff.Y - size * 0.5f, size, size,
                        WithAlpha(240, 221, 188, alpha));
                }
            }
        }

        /// <summary>
        /// Draws the dino using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDino(UiBatch ui)
        {
            Image sprite;
            float height;
            if (_game.Screen == DinoScreen.GameOver)
            {
                height = DinoGame.DinoHeight;
                sprite = _dinoHit ?? _dinoRun[0];
            }
            else if (_game.IsDucking && _game.IsGrounded)
            {
                height = DinoGame.DinoDuckHeight;
                sprite = _dinoDuck[((int) (_visualTime * 9f)) & 1];
            }
            else if (!_game.IsGrounded)
            {
                height = DinoGame.DinoHeight;
                sprite = _dinoJump ?? _dinoRun[1];
            }
            else
            {
                height = DinoGame.DinoHeight;
                int frameRate = (int) (8f + _game.Speed / 80f);
                sprite = _dinoRun[((int) (_visualTime * frameRate)) & 3];
            }

            float x = DinoGame.DinoX;
            float y = _game.DinoY - height;
            if (sprite != null)
            {
                ui.Image(sprite, x, y, DinoGame.DinoWidth, height);
            }
            else if (_icon != null)
            {
                ui.Image(_icon, x, y, DinoGame.DinoWidth, height);
            }
            else
            {
                ui.Rect(x, y, DinoGame.DinoWidth, height, new Color(58, 124, 88, 255));
                ui.Rect(x + DinoGame.DinoWidth - 16f, y + 10f, 7f, 7f, new Color(245, 245, 236, 255));
            }
        }

        /// <summary>
        /// Draws the obstacles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawObstacles(UiBatch ui)
        {
            int birdFrame = ((int) (_visualTime * 10f)) & 1;
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                DinoObstacle obstacle = _game.Obstacles[i];
                if (obstacle.IsBird)
                {
                    Image bird = _birdFrames[birdFrame];
                    if (bird != null)
                    {
                        ui.Image(bird, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height);
                    }
                    else
                    {
                        ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(92, 76, 64, 255));
                        ui.Rect(obstacle.X - 10f, obstacle.Y + 8f, 14f, 7f, new Color(120, 86, 62, 255));
                    }
                }
                else
                {
                    Image cactus = obstacle.Width <= 40f
                        ? _cactusSingle
                        : obstacle.Width <= 64f ? _cactusDouble : _cactusCluster;
                    if (cactus != null)
                    {
                        ui.Image(cactus, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height);
                    }
                    else
                    {
                        ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(52, 104, 64, 255));
                        ui.Rect(obstacle.X + 6f, obstacle.Y + 8f, 6f, obstacle.Height - 16f,
                            new Color(76, 142, 86, 255));
                    }
                }
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, 20f, 16f, 240f, 48f, Theme, false, false);
            ui.Text("SCORE " + _game.Score, 36f, 30f, Theme.Text, 1.4f);
            UiWidgets.Panel(ui, 1020f, 16f, 240f, 48f, Theme, false, false);
            ui.Text("BEST " + _game.BestScore, 1244f, 30f, Theme.BorderBright, 1.4f, UiTextAlign.Right);
            UiWidgets.Panel(ui, 470f, 16f, 340f, 48f, Theme, false, false);
            ui.Text("SPEED", 486f, 31f, Theme.Text, 1.1f);
            float speedValue = Math.Max(0f, Math.Min(1f, (_game.Speed - DinoGame.BaseSpeed) / 320f));
            UiWidgets.ProgressBar(ui, 602f, 33f, 190f, 14f, speedValue, Theme.Accent, Theme, 3);
            UiWidgets.Panel(ui, 260f, 670f, 760f, 36f, Theme, false, false);
            ui.Text("SPACE / UP JUMP  •  DOWN DUCK  •  ESC PAUSE", MenuCenterX, 680f,
                Theme.MutedText, 1.12f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private static void DrawOverlay(UiBatch ui, int alpha)
        {
            UiWidgets.ModalScrim(ui, DinoGame.DesignWidth, DinoGame.DesignHeight, alpha,
                new Color(34, 24, 14, 255));
        }
    }
}
