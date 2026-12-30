// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SnakeDirector.cs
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

namespace Alis.Sample.Snake
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Snake sample.
    /// </summary>
    public sealed class SnakeDirector : ImmediateModeGame
    {
        /// <summary>
        /// The board
        /// </summary>
        private const float BoardX = 128f;
        /// <summary>
        /// The board
        /// </summary>
        private const float BoardY = 72f;

        /// <summary>
        /// The snake game
        /// </summary>
        private readonly SnakeGame _game = new SnakeGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The logo
        /// </summary>
        private Image _logo;
        /// <summary>
        /// The head sprite
        /// </summary>
        private Image _headSprite;
        /// <summary>
        /// The body sprite
        /// </summary>
        private Image _bodySprite;
        /// <summary>
        /// The tail sprite
        /// </summary>
        private Image _tailSprite;
        /// <summary>
        /// The food sprite
        /// </summary>
        private Image _foodSprite;
        /// <summary>Food sparkles, eat bursts and death debris.</summary>
        private readonly List<SnakeParticle> _particles = new List<SnakeParticle>();
        /// <summary>Remaining red death flash.</summary>
        private float _deathFlash;
        /// <summary>Remaining golden eat flash.</summary>
        private float _eatFlash;
        /// <summary>Remaining screen shake duration.</summary>
        private float _shakeTime;
        /// <summary>Floating score popup timer.</summary>
        private float _popupTime;
        /// <summary>Floating score popup text.</summary>
        private string _popupText = string.Empty;
        /// <summary>Food sparkle emission timer.</summary>
        private float _sparkleTimer;
        /// <summary>Visual time accumulator.</summary>
        private float _visualTime;
        /// <summary>Deterministic visual random state.</summary>
        private uint _visualRandom = 0x5EA4C0DEu;
        /// <summary>Last speed tier announced.</summary>
        private int _lastSpeedTier;
        /// <summary>Center X shared by all menus.</summary>
        private const float MenuCenterX = 640f;
        /// <summary>Top Y of the main menu panel.</summary>
        private const float MainMenuTopY = 420f;
        /// <summary>Top Y of the pause menu panel.</summary>
        private const float PauseMenuTopY = 320f;
        /// <summary>Top Y of the game-over menu panel.</summary>
        private const float GameOverMenuTopY = 360f;
        /// <summary>Left X of the main-menu volume panel.</summary>
        private const float VolumePanelX = 870f;
        /// <summary>Top Y of the main-menu volume panel.</summary>
        private const float VolumePanelY = 486f;
        /// <summary>Width of the main-menu volume panel.</summary>
        private const float VolumePanelWidth = 320f;
        /// <summary>Height of the main-menu volume panel.</summary>
        private const float VolumePanelHeight = 74f;
        /// <summary>Left X of the volume slider.</summary>
        private const float VolumeSliderX = 892f;
        /// <summary>Top Y of the volume slider.</summary>
        private const float VolumeSliderY = 503f;
        /// <summary>Width of the volume slider.</summary>
        private const float VolumeSliderWidth = 276f;
        /// <summary>Text scale used by the volume slider.</summary>
        private const float VolumeSliderScale = 1.1f;
        /// <summary>Current music volume percentage.</summary>
        private float _volume = 55f;
        /// <summary>Whether the pointer is currently dragging the volume slider.</summary>
        private bool _volumeDragging;
        /// <summary>Custom pixel-garden widget theme for this sample.</summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>Creates the sample widget theme with its own emerald palette and pixel silhouette.</summary>
        /// <returns>The configured theme.</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.Pixel,
                PanelFill = new Color(10, 28, 18, 255),
                PanelRaised = new Color(16, 42, 28, 255),
                Border = new Color(72, 150, 92, 255),
                BorderBright = new Color(198, 242, 132, 255),
                Accent = new Color(198, 242, 132, 255),
                AccentSoft = new Color(240, 132, 96, 255),
                ButtonFill = new Color(16, 46, 28, 255),
                ButtonHover = new Color(24, 66, 38, 255),
                ButtonSelected = new Color(32, 92, 50, 255),
                ButtonDisabled = new Color(12, 30, 20, 255),
                Text = new Color(230, 246, 224, 255),
                MutedText = new Color(168, 204, 178, 255),
                SelectedText = new Color(250, 255, 230, 255),
                Track = new Color(4, 16, 10, 255),
                Positive = new Color(150, 238, 120, 255),
                Negative = new Color(255, 110, 96, 255)
            };
        }

        /// <summary>
        /// The snake particle class
        /// </summary>
        private sealed class SnakeParticle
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
            /// Gets or sets the value of the ring
            /// </summary>
            public bool Ring { get; set; }
        }

        /// <summary>Gets the pure simulation instance.</summary>
        public SnakeGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static SnakeDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads Snake assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _logo = TryLoadImage("snake_logo.bmp") ?? TryLoadImage("app.bmp");
            _headSprite = TryLoadImage("snake_head.bmp");
            _bodySprite = TryLoadImage("snake_body.bmp");
            _tailSprite = TryLoadImage("snake_tail.bmp");
            _foodSprite = TryLoadImage("snake_food.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, _volume);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation and pointer menu interaction.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            UpdateVolumePointer();
            HandlePointer();
            SnakeScreen beforeScreen = _game.Screen;
            int beforeScore = _game.Score;
            int beforeLength = _game.Snake.Count;
            _game.Update(deltaTime);
            if (_game.LastEvent == SnakeEvent.Eat || _game.Score > beforeScore)
            {
                _eatFlash = 0.25f;
                _popupText = "+10";
                _popupTime = 0.7f;
                PlaySound("sfx_eat.wav", 58f);
                SpawnBurst(BoardX + _game.LastEventX, BoardY + _game.LastEventY, 12, new Color(255, 214, 108, 255), 1.05f);
                SpawnRing(BoardX + _game.LastEventX, BoardY + _game.LastEventY, 46f, 0.28f, new Color(255, 226, 140, 255));
                int speedTier = _game.Score / 50;
                if (speedTier > _lastSpeedTier)
                {
                    _lastSpeedTier = speedTier;
                    PlaySound("sfx_speedup.wav", 40f);
                }
            }

            if (_game.LastEvent == SnakeEvent.Die || (beforeScreen == SnakeScreen.Playing && _game.Screen == SnakeScreen.GameOver))
            {
                _deathFlash = 0.45f;
                _shakeTime = 0.4f;
                PlaySound("sfx_die.wav", 70f);
                SpawnBurst(BoardX + _game.LastEventX, BoardY + _game.LastEventY, 22, new Color(255, 96, 88, 255), 1.45f);
                SpawnRing(BoardX + _game.LastEventX, BoardY + _game.LastEventY, 120f, 0.55f, new Color(255, 120, 104, 255));
            }

            UpdateFoodSparkles(deltaTime);
            UpdateParticles(deltaTime);
            if (_eatFlash > 0f) _eatFlash = Math.Max(0f, _eatFlash - deltaTime);
            if (_deathFlash > 0f) _deathFlash = Math.Max(0f, _deathFlash - deltaTime);
            if (_shakeTime > 0f) _shakeTime = Math.Max(0f, _shakeTime - deltaTime);
            if (_popupTime > 0f) _popupTime = Math.Max(0f, _popupTime - deltaTime);
        }

        /// <summary>Handles keyboard navigation and movement input.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (_game.Screen != SnakeScreen.Playing &&
                (key == ConsoleKey.UpArrow || key == ConsoleKey.DownArrow || key == ConsoleKey.W || key == ConsoleKey.S))
            {
                PlaySound("sfx_menu.wav", 30f);
            }
            else if (_game.Screen != SnakeScreen.Playing && (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar))
            {
                PlaySound("sfx_menu.wav", 40f);
            }
            else if (_game.Screen == SnakeScreen.Playing &&
                     (key == ConsoleKey.W || key == ConsoleKey.A || key == ConsoleKey.S || key == ConsoleKey.D ||
                      key == ConsoleKey.UpArrow || key == ConsoleKey.DownArrow || key == ConsoleKey.LeftArrow ||
                      key == ConsoleKey.RightArrow))
            {
                PlaySound("sfx_turn.wav", 22f);
            }

            switch (_game.Screen)
            {
                case SnakeScreen.Menu:
                    HandleMenuKey(key, _game.MainMenu, 420f);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateMainMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case SnakeScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.QueueDirection(0, -1);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.QueueDirection(0, 1);
                    }
                    else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
                    {
                        _game.QueueDirection(-1, 0);
                    }
                    else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
                    {
                        _game.QueueDirection(1, 0);
                    }

                    break;
                case SnakeScreen.Paused:
                    HandleMenuKey(key, _game.PauseMenu, 320f);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivatePauseMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case SnakeScreen.GameOver:
                    HandleMenuKey(key, _game.GameOverMenu, 360f);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateGameOverMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Stops the soundtrack on exit.</summary>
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
        /// Handles the menu key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="topY">The top</param>
        private static void HandleMenuKey(ConsoleKey key, UiMenu menu, float topY)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                menu.MoveSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                menu.MoveSelection(1);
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
                _game.StartGame();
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
                _game.StartGame();
            }
            else if (item == "Main Menu")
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
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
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
            if (_game.Screen == SnakeScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(point.X, point.Y, MenuCenterX, MainMenuTopY);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMainMenu();
                }
            }
            else if (_game.Screen == SnakeScreen.Paused)
            {
                int hit = _game.PauseMenu.HitTest(point.X, point.Y, MenuCenterX, PauseMenuTopY);
                if (hit >= 0)
                {
                    _game.PauseMenu.Select(hit);
                    ActivatePauseMenu();
                }
            }
            else if (_game.Screen == SnakeScreen.GameOver)
            {
                int hit = _game.GameOverMenu.HitTest(point.X, point.Y, MenuCenterX, GameOverMenuTopY);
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
            if (Context == null || _game.Screen != SnakeScreen.Menu)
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

        /// <summary>Draws compact score chips below a modal panel for the active run.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="y">Top Y.</param>
        private void DrawModalStats(UiBatch ui, float y)
        {
            UiWidgets.Chip(ui, 416f, y, 204f, 38f, "SCORE " + _game.Score, Theme, null, 1.15f);
            UiWidgets.Chip(ui, 632f, y, 232f, 38f, "BEST " + _game.BestScore, Theme, Theme.AccentSoft, 1.15f);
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
                float speed = (45f + NextVisual() * 130f) * scale;
                _particles.Add(new SnakeParticle
                {
                    X = x,
                    Y = y,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed,
                    Size = 5f + NextVisual() * 6f,
                    Duration = 0.28f + NextVisual() * 0.3f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -260f + NextVisual() * 520f,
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
            _particles.Add(new SnakeParticle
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
        /// Updates the food sparkles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateFoodSparkles(float deltaTime)
        {
            if (_game.Screen != SnakeScreen.Playing)
            {
                return;
            }

            _sparkleTimer -= deltaTime;
            if (_sparkleTimer > 0f)
            {
                return;
            }

            _sparkleTimer = 0.12f + NextVisual() * 0.1f;
            float fx = BoardX + _game.Food.X * SnakeGame.CellSize + SnakeGame.CellSize * 0.5f;
            float fy = BoardY + _game.Food.Y * SnakeGame.CellSize + SnakeGame.CellSize * 0.5f;
            _particles.Add(new SnakeParticle
            {
                X = fx + (NextVisual() - 0.5f) * 18f,
                Y = fy + (NextVisual() - 0.5f) * 18f,
                Vx = (NextVisual() - 0.5f) * 18f,
                Vy = -16f - NextVisual() * 20f,
                Size = 3f + NextVisual() * 4f,
                Duration = 0.45f + NextVisual() * 0.3f,
                Color = new Color(255, 128, 96, 210)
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
                SnakeParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vx *= Math.Max(0f, 1f - deltaTime * 1.5f);
                particle.Vy *= Math.Max(0f, 1f - deltaTime * 1.5f);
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
                SnakeParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                if (particle.Ring)
                {
                    DrawRing(ui, particle.X, particle.Y, particle.Size * (0.22f + 0.78f * t),
                        new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha));
                    continue;
                }

                float size = particle.Size * (1f - t * 0.35f);
                Color color = new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha);
                ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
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
            const int segments = 24;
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

        /// <summary>Draws the board, HUD and menus in logical design coordinates.</summary>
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

            float shakeX = _shakeTime > 0f ? MathF.Sin(_visualTime * 88f) * 7f * (_shakeTime / 0.4f) : 0f;
            float shakeY = _shakeTime > 0f ? MathF.Cos(_visualTime * 71f) * 5f * (_shakeTime / 0.4f) : 0f;
            float boardX = BoardX + shakeX;
            float boardY = BoardY + shakeY;
            ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 18, 12, 255));
            UiWidgets.Panel(ui, boardX - 16f, boardY - 16f, 1056f, 608f, Theme, false, true);
            ui.Rect(boardX, boardY, SnakeGame.GridWidth * SnakeGame.CellSize, SnakeGame.GridHeight * SnakeGame.CellSize,
                new Color(14, 34, 22, 255));
            for (int x = 0; x <= SnakeGame.GridWidth; x++)
            {
                ui.Line(boardX + x * SnakeGame.CellSize, boardY, boardX + x * SnakeGame.CellSize,
                    boardY + SnakeGame.GridHeight * SnakeGame.CellSize, 1f, new Color(28, 62, 38, 180));
            }

            for (int y = 0; y <= SnakeGame.GridHeight; y++)
            {
                ui.Line(boardX, boardY + y * SnakeGame.CellSize, boardX + SnakeGame.GridWidth * SnakeGame.CellSize,
                    boardY + y * SnakeGame.CellSize, 1f, new Color(28, 62, 38, 180));
            }

            DrawFood(ui, shakeX, shakeY);
            DrawSnake(ui, shakeX, shakeY);
            DrawParticles(ui);
            if (_eatFlash > 0f)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(255, 220, 118, (int) Math.Min(40f, _eatFlash * 160f)));
            }

            if (_deathFlash > 0f)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(255, 76, 70, (int) Math.Min(115f, _deathFlash * 260f)));
            }

            bool modal = _game.Screen == SnakeScreen.Paused || _game.Screen == SnakeScreen.GameOver;
            if (!modal && _popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.4f);
                float popupY = Math.Max(boardY + 8f, boardY - 26f - (0.7f - _popupTime) * 26f);
                ui.Text(_popupText, boardX + _game.Food.X * SnakeGame.CellSize, popupY,
                    new Color(255, 238, 154, (int) (255 * alpha)), 1.2f, UiTextAlign.Center);
            }

            if (!modal)
            {
                DrawHud(ui);
            }

            if (_game.Screen == SnakeScreen.Menu)
            {
                UiWidgets.ModalScrim(ui, 1280f, 720f, 200, new Color(4, 12, 8, 255));
                if (_logo != null)
                {
                    ui.Image(_logo, 550f, 142f, 180f, 180f);
                }

                ui.Text("SNAKE", MenuCenterX, 62f, Theme.Accent, 4.4f, UiTextAlign.Center);
                DrawAppleMotif(ui, 470f, 82f);
                DrawAppleMotif(ui, 788f, 82f);
                ui.Text("EAT • GROW • SURVIVE", MenuCenterX, 340f, Theme.MutedText, 1.3f,
                    UiTextAlign.Center);
                UiWidgets.Panel(ui, 90f, 486f, 310f, 74f, Theme, false, false);
                ui.Text("WASD / ARROWS  •  ESC PAUSE", 245f, 515f, Theme.MutedText, 1.1f,
                    UiTextAlign.Center);
                DrawVolumeSlider(ui);
                DrawMenuPanel(ui, _game.MainMenu, MenuCenterX, MainMenuTopY, "MAIN MENU", hasPointer, pointer);
            }
            else if (_game.Screen == SnakeScreen.Paused)
            {
                UiWidgets.ModalScrim(ui, 1280f, 720f, 216, new Color(4, 12, 8, 255));
                DrawMenuPanel(ui, _game.PauseMenu, MenuCenterX, PauseMenuTopY, "PAUSED", hasPointer, pointer);
                DrawModalStats(ui, 532f);
            }
            else if (_game.Screen == SnakeScreen.GameOver)
            {
                UiWidgets.ModalScrim(ui, 1280f, 720f, 220, new Color(4, 12, 8, 255));
                DrawMenuPanel(ui, _game.GameOverMenu, MenuCenterX, GameOverMenuTopY, "GAME OVER",
                    hasPointer, pointer);
                DrawModalStats(ui, 572f);
            }
        }

        /// <summary>Draws the in-run HUD panels, speed bar and control hint.</summary>
        /// <param name="ui">Target batch.</param>
        private void DrawHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, 20f, 8f, 260f, 40f, Theme, false, false);
            ui.Text("SCORE " + _game.Score, 36f, 18f, Theme.Text, 1.4f);
            UiWidgets.Panel(ui, 1000f, 8f, 260f, 40f, Theme, false, false);
            ui.Text("BEST " + _game.BestScore, 1244f, 18f, Theme.Accent, 1.4f, UiTextAlign.Right);
            UiWidgets.Panel(ui, 450f, 8f, 380f, 40f, Theme, false, false);
            ui.Text("SPEED", 466f, 18f, Theme.Text, 1.1f);
            float speedValue = Math.Max(0f, Math.Min(1f,
                (SnakeGame.InitialTickSeconds - _game.TickSeconds) /
                (SnakeGame.InitialTickSeconds - SnakeGame.MinimumTickSeconds)));
            UiWidgets.ProgressBar(ui, 570f, 21f, 240f, 12f, speedValue, Theme.Accent, Theme, 3);
            UiWidgets.Panel(ui, 420f, 676f, 440f, 34f, Theme, false, false);
            ui.Text("WASD / ARROWS  •  ESC PAUSE", MenuCenterX, 685f, Theme.MutedText, 1.1f,
                UiTextAlign.Center);
        }

        /// <summary>Draws a tiny pixel-art apple accent used as a menu motif.</summary>
        /// <param name="ui">Target batch.</param>
        /// <param name="x">Left X.</param>
        /// <param name="y">Top Y.</param>
        private static void DrawAppleMotif(UiBatch ui, float x, float y)
        {
            ui.Rect(x + 6f, y, 6f, 8f, new Color(104, 74, 44, 255));
            ui.Rect(x + 10f, y - 2f, 8f, 5f, new Color(110, 198, 102, 255));
            ui.Rect(x + 2f, y + 7f, 20f, 18f, new Color(224, 76, 64, 255));
            ui.Rect(x + 5f, y + 10f, 6f, 5f, new Color(255, 138, 112, 255));
        }

        /// <summary>
        /// Draws the food using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFood(UiBatch ui, float offsetX, float offsetY)
        {
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 6f);
            float x = BoardX + offsetX + _game.Food.X * SnakeGame.CellSize;
            float y = BoardY + offsetY + _game.Food.Y * SnakeGame.CellSize;
            ui.Outline(x + 1f - pulse * 2f, y + 1f - pulse * 2f, SnakeGame.CellSize - 2f + pulse * 4f,
                SnakeGame.CellSize - 2f + pulse * 4f, 2f, new Color(255, 170, 100, (int) (90 + 85 * pulse)));
            if (_foodSprite != null)
            {
                float bob = (float) Math.Sin(_visualTime * 5f) * 1.5f;
                ui.Image(_foodSprite, x + 1f, y + 1f + bob, SnakeGame.CellSize - 2f, SnakeGame.CellSize - 2f);
            }
            else
            {
                ui.Rect(x + 5f, y + 5f, SnakeGame.CellSize - 10f, SnakeGame.CellSize - 10f, new Color(240, 84, 68, 255));
                ui.Rect(x + 9f, y + 9f, 6f, 6f, new Color(255, 214, 140, 255));
            }
        }

        /// <summary>
        /// Draws the snake using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSnake(UiBatch ui, float offsetX, float offsetY)
        {
            for (int i = 0; i < _game.Snake.Count; i++)
            {
                SnakePoint point = _game.Snake[i];
                float x = BoardX + offsetX + point.X * SnakeGame.CellSize;
                float y = BoardY + offsetY + point.Y * SnakeGame.CellSize;
                float dx;
                float dy;
                if (i == 0)
                {
                    dx = _game.DirectionX;
                    dy = _game.DirectionY;
                }
                else
                {
                    SnakePoint ahead = _game.Snake[i - 1];
                    dx = ahead.X - point.X;
                    dy = ahead.Y - point.Y;
                }

                if (dx == 0f && dy == 0f)
                {
                    dx = 1f;
                }

                float angle = (float) (Math.Atan2(dy, dx) * 180.0 / Math.PI);
                Image sprite = i == 0 ? _headSprite : i == _game.Snake.Count - 1 ? _tailSprite : _bodySprite;
                if (sprite != null)
                {
                    float inset = i == 0 ? 0f : 2f;
                    ui.Image(sprite, x + inset, y + inset, SnakeGame.CellSize - inset * 2f,
                        SnakeGame.CellSize - inset * 2f, new Color(255, 255, 255, 255), angle);
                }
                else
                {
                    Color color = i == 0
                        ? new Color(170, 245, 120, 255)
                        : new Color(70 - Math.Min(35, i), 190 - Math.Min(80, i * 2), 90, 255);
                    ui.Rect(x + 2f, y + 2f, SnakeGame.CellSize - 4f, SnakeGame.CellSize - 4f, color);
                }

                if (i == 0)
                {
                    float glow = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 6f);
                    ui.Outline(x - glow * 2f, y - glow * 2f, SnakeGame.CellSize + glow * 4f,
                        SnakeGame.CellSize + glow * 4f, 2f, new Color(210, 255, 170, (int) (80 + 80 * glow)));
                }
            }
        }
    }
}
