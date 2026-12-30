// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PongDirector.cs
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

namespace Alis.Sample.Pong
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Pong sample.
    /// </summary>
    public sealed class PongDirector : ImmediateModeGame
    {
        /// <summary>
        /// The pong game
        /// </summary>
        private readonly PongGame _game = new PongGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The logo
        /// </summary>
        private Image _logo;
        /// <summary>
        /// The ball sprite
        /// </summary>
        private Image _ballSprite;
        /// <summary>
        /// The left paddle sprite
        /// </summary>
        private Image _leftPaddleSprite;
        /// <summary>
        /// The right paddle sprite
        /// </summary>
        private Image _rightPaddleSprite;
        /// <summary>
        /// The court emblem
        /// </summary>
        private Image _courtEmblem;
        /// <summary>
        /// The left up
        /// </summary>
        private bool _leftUp;
        /// <summary>
        /// The left down
        /// </summary>
        private bool _leftDown;
        /// <summary>
        /// The right up
        /// </summary>
        private bool _rightUp;
        /// <summary>
        /// The right down
        /// </summary>
        private bool _rightDown;
        /// <summary>Ball trail, impact sparks and score bursts.</summary>
        private readonly List<PongParticle> _particles = new List<PongParticle>();
        /// <summary>Remaining score flash.</summary>
        private float _scoreFlash;
        /// <summary>Remaining paddle impact flash.</summary>
        private float _paddleFlash;
        /// <summary>Remaining wall bounce flash.</summary>
        private float _wallFlash;
        /// <summary>Remaining screen shake time.</summary>
        private float _shakeTime;
        /// <summary>Ball trail emission timer.</summary>
        private float _trailTimer;
        /// <summary>Visual time accumulator for pulse/shake phases.</summary>
        private float _visualTime;
        /// <summary>Floating score popup timer.</summary>
        private float _popupTime;
        /// <summary>Floating score popup text.</summary>
        private string _popupText = string.Empty;
        /// <summary>Deterministic visual random state.</summary>
        private uint _visualRandom = 0x50A6C0DEu;
        /// <summary>Center X shared by all menus.</summary>
        private const float MenuCenterX = 640f;
        /// <summary>Top Y of the main menu panel.</summary>
        private const float MainMenuTopY = 310f;
        /// <summary>Top Y of the pause menu panel.</summary>
        private const float PauseMenuTopY = 280f;
        /// <summary>Top Y of the game-over menu panel.</summary>
        private const float GameOverMenuTopY = 320f;
        /// <summary>Left X of the main-menu volume panel.</summary>
        private const float VolumePanelX = 420f;
        /// <summary>Top Y of the main-menu volume panel.</summary>
        private const float VolumePanelY = 578f;
        /// <summary>Width of the main-menu volume panel.</summary>
        private const float VolumePanelWidth = 440f;
        /// <summary>Height of the main-menu volume panel.</summary>
        private const float VolumePanelHeight = 76f;
        /// <summary>Left X of the volume slider.</summary>
        private const float VolumeSliderX = 444f;
        /// <summary>Top Y of the volume slider.</summary>
        private const float VolumeSliderY = 596f;
        /// <summary>Width of the volume slider.</summary>
        private const float VolumeSliderWidth = 392f;
        /// <summary>Text scale used by the volume slider.</summary>
        private const float VolumeSliderScale = 1.1f;
        /// <summary>Current music volume percentage.</summary>
        private float _volume = 55f;
        /// <summary>Whether the pointer is currently dragging the volume slider.</summary>
        private bool _volumeDragging;
        /// <summary>Custom neon arcade widget theme for this sample.</summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>Creates the sample widget theme with its own neon palette and sharp silhouette.</summary>
        /// <returns>The configured theme.</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.Sharp,
                PanelFill = new Color(10, 16, 30, 255),
                PanelRaised = new Color(18, 28, 50, 255),
                Border = new Color(70, 132, 190, 255),
                BorderBright = new Color(255, 214, 130, 255),
                Accent = new Color(255, 214, 130, 255),
                AccentSoft = new Color(96, 208, 255, 255),
                ButtonFill = new Color(16, 28, 52, 255),
                ButtonHover = new Color(24, 44, 78, 255),
                ButtonSelected = new Color(32, 74, 118, 255),
                ButtonDisabled = new Color(14, 20, 32, 255),
                Text = new Color(236, 244, 255, 255),
                MutedText = new Color(172, 194, 220, 255),
                SelectedText = new Color(255, 250, 226, 255),
                Track = new Color(6, 10, 22, 255),
                Positive = new Color(110, 232, 156, 255),
                Negative = new Color(255, 140, 112, 255)
            };
        }

        /// <summary>
        /// The pong particle class
        /// </summary>
        private sealed class PongParticle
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
            /// Gets or sets the value of the color
            /// </summary>
            public Color Color { get; set; }
            /// <summary>
            /// Gets or sets the value of the ring
            /// </summary>
            public bool Ring { get; set; }
            /// <summary>
            /// Gets or sets the value of the trail
            /// </summary>
            public bool Trail { get; set; }
        }

        /// <summary>Gets the pure simulation instance.</summary>
        public PongGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static PongDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads the Pong assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _logo = TryLoadImage("pong_logo.bmp") ?? TryLoadImage("app.bmp");
            _ballSprite = TryLoadImage("pong_ball.bmp");
            _leftPaddleSprite = TryLoadImage("pong_paddle_left.bmp");
            _rightPaddleSprite = TryLoadImage("pong_paddle_right.bmp");
            _courtEmblem = TryLoadImage("pong_court_emblem.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, _volume);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the match and menu pointer interaction.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            UpdateVolumePointer();
            HandleMenuPointer();
            PongScreen beforeScreen = _game.Screen;
            if (_game.Screen == PongScreen.Playing)
            {
                int beforeLeft = _game.LeftScore;
                int beforeRight = _game.RightScore;
                _game.Update(deltaTime, _leftUp, _leftDown, _rightUp, _rightDown);
                HandleGameEvent(_game.LastEvent);
                if (_game.LeftScore > beforeLeft || _game.RightScore > beforeRight)
                {
                    _popupText = _game.LeftScore > beforeLeft ? "PLAYER 1 SCORES" : (_game.TwoPlayers ? "PLAYER 2 SCORES" : "CPU SCORES");
                    _popupTime = 0.85f;
                }
            }

            if (_game.Screen == PongScreen.GameOver && beforeScreen != PongScreen.GameOver)
            {
                PlaySound("sfx_win.wav", 62f);
                SpawnRing(640f, 360f, 300f, 0.75f, new Color(255, 230, 150, 255));
                SpawnBurst(640f, 360f, 24, new Color(255, 226, 140, 255), 1.5f);
            }

            UpdateTrail(deltaTime);
            UpdateParticles(deltaTime);
            if (_scoreFlash > 0f) _scoreFlash = Math.Max(0f, _scoreFlash - deltaTime);
            if (_paddleFlash > 0f) _paddleFlash = Math.Max(0f, _paddleFlash - deltaTime);
            if (_wallFlash > 0f) _wallFlash = Math.Max(0f, _wallFlash - deltaTime);
            if (_shakeTime > 0f) _shakeTime = Math.Max(0f, _shakeTime - deltaTime);
            if (_popupTime > 0f) _popupTime = Math.Max(0f, _popupTime - deltaTime);
        }

        /// <summary>Handles keyboard input for menus and paddles.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (_game.Screen != PongScreen.Playing &&
                (key == ConsoleKey.UpArrow || key == ConsoleKey.DownArrow || key == ConsoleKey.W || key == ConsoleKey.S))
            {
                PlaySound("sfx_menu.wav", 30f);
            }
            else if (_game.Screen != PongScreen.Playing && (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar))
            {
                PlaySound("sfx_menu.wav", 42f);
            }

            if (IsLeftUp(key))
            {
                _leftUp = true;
            }

            if (IsLeftDown(key))
            {
                _leftDown = true;
            }

            if (IsRightUp(key))
            {
                _rightUp = true;
            }

            if (IsRightDown(key))
            {
                _rightDown = true;
            }

            switch (_game.Screen)
            {
                case PongScreen.Menu:
                    HandleMainMenuKey(key);
                    break;
                case PongScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case PongScreen.Paused:
                    HandlePauseKey(key);
                    break;
                case PongScreen.GameOver:
                    HandleGameOverKey(key);
                    break;
            }
        }

        /// <summary>Keeps held movement flags synchronized.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (IsLeftUp(key))
            {
                _leftUp = true;
            }

            if (IsLeftDown(key))
            {
                _leftDown = true;
            }

            if (IsRightUp(key))
            {
                _rightUp = true;
            }

            if (IsRightDown(key))
            {
                _rightDown = true;
            }
        }

        /// <summary>Clears movement flags when keys are released.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            if (IsLeftUp(key))
            {
                _leftUp = false;
            }

            if (IsLeftDown(key))
            {
                _leftDown = false;
            }

            if (IsRightUp(key))
            {
                _rightUp = false;
            }

            if (IsRightDown(key))
            {
                _rightDown = false;
            }
        }

        /// <summary>Stops background music on exit.</summary>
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
        /// Handles the main menu key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleMainMenuKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MainMenu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MainMenu.MoveSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                ActivateMainMenu();
            }
            else if (key == ConsoleKey.Escape)
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "1 Player")
            {
                ResetInput();
                _game.StartMatch(false);
            }
            else if (item == "2 Players")
            {
                ResetInput();
                _game.StartMatch(true);
            }
            else if (item == "Quit")
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Handles the pause key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePauseKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.PauseMenu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.PauseMenu.MoveSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                ActivatePauseMenu();
            }
            else if (key == ConsoleKey.Escape)
            {
                _game.Resume();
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
                _game.StartMatch(_game.TwoPlayers);
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Handles the game over key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleGameOverKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W || key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.GameOverMenu.MoveSelection(key == ConsoleKey.UpArrow || key == ConsoleKey.W ? -1 : 1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                ActivateGameOverMenu();
            }
            else if (key == ConsoleKey.Escape)
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Play Again")
            {
                _game.StartMatch(_game.TwoPlayers);
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Handles the menu pointer
        /// </summary>
        private void HandleMenuPointer()
        {
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left) || _volumeDragging)
            {
                return;
            }

            Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == PongScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(logical.X, logical.Y, MenuCenterX, MainMenuTopY);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMainMenu();
                }
            }
            else if (_game.Screen == PongScreen.Paused)
            {
                int hit = _game.PauseMenu.HitTest(logical.X, logical.Y, MenuCenterX, PauseMenuTopY);
                if (hit >= 0)
                {
                    _game.PauseMenu.Select(hit);
                    ActivatePauseMenu();
                }
            }
            else if (_game.Screen == PongScreen.GameOver)
            {
                int hit = _game.GameOverMenu.HitTest(logical.X, logical.Y, MenuCenterX, GameOverMenuTopY);
                if (hit >= 0)
                {
                    _game.GameOverMenu.Select(hit);
                    ActivateGameOverMenu();
                }
            }
        }

        /// <summary>Updates the main-menu volume slider from pointer press and drag input.</summary>
        private void UpdateVolumePointer()
        {
            if (Context == null || _game.Screen != PongScreen.Menu)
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
                Theme.Accent, titleScale, UiTextAlign.Center);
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

        /// <summary>Draws a modal scoreboard with both player labels and current scores.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="y">Top Y.</param>
        private void DrawModalScoreboard(UiBatch ui, float y)
        {
            UiWidgets.Panel(ui, 390f, y, 500f, 72f, Theme, false, true);
            ui.Text("PLAYER 1", 412f, y + 11f, Theme.AccentSoft, 1f);
            ui.Text(_game.LeftScore.ToString(), 412f, y + 27f, Theme.AccentSoft, 2f);
            ui.Rect(638f, y + 12f, 2f, 48f, new Color(70, 132, 190, 160));
            ui.Text(_game.TwoPlayers ? "PLAYER 2" : "CPU", 868f, y + 11f, new Color(255, 158, 116, 255),
                1f, UiTextAlign.Right);
            ui.Text(_game.RightScore.ToString(), 868f, y + 27f, new Color(255, 158, 116, 255), 2f,
                UiTextAlign.Right);
        }

        /// <summary>Draws the in-match HUD panels, score progress bars and control hints.</summary>
        /// <param name="ui">Target batch.</param>
        private void DrawPlayingHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, 70f, 8f, 290f, 60f, Theme, false, false);
            ui.Text(_game.LeftScore.ToString(), 94f, 19f, Theme.AccentSoft, 2.4f);
            ui.Text("PLAYER 1", 148f, 13f, Theme.Text, 1f);
            UiWidgets.ProgressBar(ui, 148f, 36f, 184f, 10f, _game.LeftScore / (float) PongGame.WinningScore,
                Theme.AccentSoft, Theme, 4);

            UiWidgets.Panel(ui, 920f, 8f, 290f, 60f, Theme, false, false);
            ui.Text(_game.RightScore.ToString(), 1186f, 19f, new Color(255, 158, 116, 255), 2.4f,
                UiTextAlign.Right);
            ui.Text(_game.TwoPlayers ? "PLAYER 2" : "CPU", 1132f, 13f, Theme.Text, 1f, UiTextAlign.Right);
            UiWidgets.ProgressBar(ui, 948f, 36f, 184f, 10f, _game.RightScore / (float) PongGame.WinningScore,
                new Color(255, 158, 116, 255), Theme, 4);

            UiWidgets.Panel(ui, 532f, 16f, 216f, 44f, Theme, false, false);
            ui.Text("FIRST TO " + PongGame.WinningScore, MenuCenterX, 29f, Theme.Accent, 1.1f,
                UiTextAlign.Center);

            UiWidgets.Chip(ui, 160f, 660f, 170f, 36f, "W / S", Theme, Theme.AccentSoft, 1.1f);
            UiWidgets.Chip(ui, 535f, 660f, 210f, 36f, "ESC PAUSE", Theme, Theme.Accent, 1.1f);
            UiWidgets.Chip(ui, 950f, 660f, 170f, 36f, _game.TwoPlayers ? "UP / DOWN" : "CPU", Theme,
                new Color(255, 158, 116, 255), 1.1f);

            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.2f);
                ui.Text(_popupText, MenuCenterX, 142f - (0.85f - _popupTime) * 26f,
                    new Color(255, 238, 176, (int) (255 * alpha)), 1.5f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Handles the game event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void HandleGameEvent(PongEvent gameEvent)
        {
            if (gameEvent == PongEvent.PaddleHit)
            {
                _paddleFlash = 0.18f;
                _shakeTime = Math.Max(_shakeTime, 0.12f);
                PlaySound("sfx_paddle.wav", 56f);
                SpawnBurst(_game.LastEventX, _game.LastEventY, 8, new Color(150, 228, 255, 255), 0.95f);
                SpawnRing(_game.LastEventX, _game.LastEventY, 46f, 0.24f, new Color(150, 228, 255, 255));
            }
            else if (gameEvent == PongEvent.WallBounce)
            {
                _wallFlash = 0.14f;
                PlaySound("sfx_wall.wav", 46f);
                SpawnBurst(_game.LastEventX, _game.LastEventY, 5, new Color(255, 214, 150, 255), 0.7f);
            }
            else if (gameEvent == PongEvent.Score)
            {
                _scoreFlash = 0.4f;
                _shakeTime = 0.2f;
                PlaySound("sfx_score.wav", 60f);
                SpawnRing(_game.LastEventX, _game.LastEventY, 120f, 0.45f, new Color(255, 122, 100, 255));
                SpawnBurst(_game.LastEventX, _game.LastEventY, 16, new Color(255, 130, 100, 255), 1.25f);
            }
            else if (gameEvent == PongEvent.Win)
            {
                _scoreFlash = 0.55f;
                PlaySound("sfx_win.wav", 62f);
            }
        }

        /// <summary>
        /// Updates the trail using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateTrail(float deltaTime)
        {
            if (_game.Screen != PongScreen.Playing)
            {
                return;
            }

            _trailTimer -= deltaTime;
            if (_trailTimer > 0f)
            {
                return;
            }

            _trailTimer = 0.025f;
            Color color = _game.BallVx < 0f ? new Color(120, 220, 255, 180) : new Color(255, 160, 120, 180);
            _particles.Add(new PongParticle
            {
                X = _game.BallX + (NextVisual() - 0.5f) * 4f,
                Y = _game.BallY + (NextVisual() - 0.5f) * 4f,
                Vx = -_game.BallVx * 0.04f,
                Vy = -_game.BallVy * 0.04f,
                Size = PongGame.BallSize * (0.65f + NextVisual() * 0.2f),
                Duration = 0.18f + NextVisual() * 0.08f,
                Color = color,
                Trail = true
            });
        }

        /// <summary>
        /// Spawns the burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void SpawnBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (65f + NextVisual() * 150f) * scale;
                _particles.Add(new PongParticle
                {
                    X = x,
                    Y = y,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = 6f + NextVisual() * 6f,
                    Duration = 0.22f + NextVisual() * 0.28f,
                    Color = color
                });
            }
        }

        /// <summary>
        /// Spawns the ring using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="duration">The duration</param>
        /// <param name="color">The color</param>
        private void SpawnRing(float x, float y, float size, float duration, Color color)
        {
            _particles.Add(new PongParticle
            {
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Color = color,
                Ring = true
            });
        }

        /// <summary>
        /// Updates the particles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                PongParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 2.2f);
                particle.Vy *= Math.Max(0f, 1f - deltaTime * 2.2f);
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
                PongParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                if (particle.Ring)
                {
                    DrawRing(ui, particle.X, particle.Y, particle.Size * (0.2f + 0.8f * t),
                        new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha));
                    continue;
                }

                float size = particle.Size * (particle.Trail ? (1f - t * 0.5f) : (1f - t * 0.25f));
                ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size,
                    new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha));
            }
        }

        /// <summary>
        /// Draws the ring using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawRing(UiBatch ui, float centerX, float centerY, float radius, Color color)
        {
            const int segments = 26;
            float previousX = centerX + radius;
            float previousY = centerY;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                ui.Line(previousX, previousY, x, y, 2.5f, color);
                previousX = x;
                previousY = y;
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

        /// <summary>Draws the playfield and menus in logical design coordinates.</summary>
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

            ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 10, 20, 255));
            ui.Rect(PongGame.FieldLeft, PongGame.FieldTop, PongGame.FieldRight - PongGame.FieldLeft,
                PongGame.FieldBottom - PongGame.FieldTop, new Color(15, 24, 42, 255));
            ui.Outline(PongGame.FieldLeft, PongGame.FieldTop, PongGame.FieldRight - PongGame.FieldLeft,
                PongGame.FieldBottom - PongGame.FieldTop, 3f, new Color(90, 170, 230, 255));
            if (_courtEmblem != null)
            {
                ui.Image(_courtEmblem, 592f, 312f, 96f, 96f, new Color(255, 255, 255, 125));
            }
            for (float y = PongGame.FieldTop + 14f; y < PongGame.FieldBottom - 14f; y += 34f)
            {
                ui.Rect(638f, y, 4f, 18f, new Color(60, 110, 160, 200));
            }

            if (_game.Screen == PongScreen.Menu)
            {
                DrawMenu(ui, hasPointer, pointer);
                return;
            }

            float shakeX = _shakeTime > 0f ? MathF.Sin(_visualTime) * 6f * (_shakeTime / 0.32f) : 0f;
            float shakeY = _shakeTime > 0f ? MathF.Cos(_visualTime * 1.3f) * 4f * (_shakeTime / 0.32f) : 0f;
            float leftX = PongGame.FieldLeft + 30f - PongGame.PaddleWidth * 0.5f;
            float rightX = PongGame.FieldRight - 30f - PongGame.PaddleWidth * 0.5f;
            DrawPaddle(ui, leftX + shakeX, _game.LeftPaddleY + shakeY, new Color(80, 210, 255, 255), _leftPaddleSprite);
            DrawPaddle(ui, rightX + shakeX, _game.RightPaddleY + shakeY, new Color(255, 130, 90, 255), _rightPaddleSprite);
            DrawParticles(ui);
            float ballGlow = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 7f);
            ui.Outline(_game.BallX - PongGame.BallSize * 0.5f - 4f - ballGlow * 2f + shakeX,
                _game.BallY - PongGame.BallSize * 0.5f - 4f - ballGlow * 2f + shakeY,
                PongGame.BallSize + 8f + ballGlow * 4f, PongGame.BallSize + 8f + ballGlow * 4f, 2f,
                new Color(255, 238, 170, 110));
            if (_ballSprite != null)
            {
                ui.Image(_ballSprite, _game.BallX - 13f + shakeX, _game.BallY - 13f + shakeY, 26f, 26f);
            }
            else
            {
                ui.Rect(_game.BallX - PongGame.BallSize * 0.5f + shakeX, _game.BallY - PongGame.BallSize * 0.5f + shakeY,
                    PongGame.BallSize, PongGame.BallSize, new Color(255, 248, 220, 255));
            }
            bool modal = _game.Screen == PongScreen.Paused || _game.Screen == PongScreen.GameOver;
            if (!modal)
            {
                DrawPlayingHud(ui);
            }

            if (_paddleFlash > 0f)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(120, 220, 255, (int) Math.Min(38f, _paddleFlash * 180f)));
            }

            if (_wallFlash > 0f)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(255, 214, 150, (int) Math.Min(30f, _wallFlash * 160f)));
            }

            if (_scoreFlash > 0f)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(255, 120, 100, (int) Math.Min(58f, _scoreFlash * 150f)));
            }

            if (_game.Screen == PongScreen.Paused)
            {
                UiWidgets.ModalScrim(ui, 1280f, 720f, 212, new Color(4, 8, 20, 255));
                DrawMenuPanel(ui, _game.PauseMenu, MenuCenterX, PauseMenuTopY, "PAUSED", hasPointer, pointer);
                DrawModalScoreboard(ui, 548f);
            }
            else if (_game.Screen == PongScreen.GameOver)
            {
                UiWidgets.ModalScrim(ui, 1280f, 720f, 216, new Color(4, 8, 20, 255));
                DrawMenuPanel(ui, _game.GameOverMenu, MenuCenterX, GameOverMenuTopY, _game.WinnerText,
                    hasPointer, pointer);
                DrawModalScoreboard(ui, 588f);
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
            UiWidgets.ModalScrim(ui, 1280f, 720f, 132, new Color(4, 8, 18, 255));
            ui.Text("PONG", MenuCenterX, 62f, new Color(255, 224, 130, 255), 4.2f, UiTextAlign.Center);
            ui.Rect(438f, 188f, 122f, 3f, new Color(96, 208, 255, 190));
            ui.Rect(720f, 188f, 122f, 3f, new Color(255, 158, 116, 190));
            if (_logo != null)
            {
                ui.Image(_logo, MenuCenterX - 46f, 134f, 92f, 92f);
            }

            ui.Text("Classic arcade tennis", MenuCenterX, 244f, new Color(184, 208, 232, 255), 1.35f,
                UiTextAlign.Center);
            DrawVolumeSlider(ui);
            DrawMenuPanel(ui, _game.MainMenu, MenuCenterX, MainMenuTopY, "MAIN MENU", hasPointer, pointer);
            UiWidgets.Panel(ui, 220f, 664f, 840f, 38f, Theme, false, false);
            ui.Text("W/S or UP/DOWN to select, ENTER to confirm", MenuCenterX, 675f, Theme.MutedText,
                1.1f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the paddle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="centerY">The center</param>
        /// <param name="color">The color</param>
        private static void DrawPaddle(UiBatch ui, float x, float centerY, Color color, Image sprite)
        {
            if (sprite != null)
            {
                float width = PongGame.PaddleWidth + 6f;
                float height = PongGame.PaddleHeight + 6f;
                ui.Image(sprite, x + PongGame.PaddleWidth * 0.5f - width * 0.5f, centerY - height * 0.5f,
                    width, height, new Color(255, 255, 255, 255));
            }
            else
            {
                ui.Rect(x, centerY - PongGame.PaddleHeight * 0.5f, PongGame.PaddleWidth, PongGame.PaddleHeight, color);
            }
        }

        /// <summary>
        /// Ises the left up using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool IsLeftUp(ConsoleKey key) => key == ConsoleKey.W || key == ConsoleKey.UpArrow;

        /// <summary>
        /// Ises the left down using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool IsLeftDown(ConsoleKey key) => key == ConsoleKey.S || key == ConsoleKey.DownArrow;

        /// <summary>
        /// Ises the right up using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool IsRightUp(ConsoleKey key) => key == ConsoleKey.UpArrow;

        /// <summary>
        /// Ises the right down using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool IsRightDown(ConsoleKey key) => key == ConsoleKey.DownArrow;

        /// <summary>
        /// Resets the input
        /// </summary>
        private void ResetInput()
        {
            _leftUp = false;
            _leftDown = false;
            _rightUp = false;
            _rightDown = false;
        }
    }
}
