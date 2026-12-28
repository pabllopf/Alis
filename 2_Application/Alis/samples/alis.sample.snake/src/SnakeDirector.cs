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

        private sealed class SnakeParticle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Vx { get; set; }
            public float Vy { get; set; }
            public float Age { get; set; }
            public float Duration { get; set; }
            public float Size { get; set; }
            public float Rotation { get; set; }
            public float RotationSpeed { get; set; }
            public Color Color { get; set; }
            public bool Ring { get; set; }
        }

        /// <summary>Gets the pure simulation instance.</summary>
        public SnakeGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static SnakeDirector()
        {
            SampleLocalization.Initialize(typeof(SnakeDirector).Assembly);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads Snake assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _logo = TryLoadImage("app.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 55f);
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
                int hit = _game.MainMenu.HitTest(point.X, point.Y, 640f, 420f);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMainMenu();
                }
            }
            else if (_game.Screen == SnakeScreen.Paused)
            {
                int hit = _game.PauseMenu.HitTest(point.X, point.Y, 640f, 320f);
                if (hit >= 0)
                {
                    _game.PauseMenu.Select(hit);
                    ActivatePauseMenu();
                }
            }
            else if (_game.Screen == SnakeScreen.GameOver)
            {
                int hit = _game.GameOverMenu.HitTest(point.X, point.Y, 640f, 360f);
                if (hit >= 0)
                {
                    _game.GameOverMenu.Select(hit);
                    ActivateGameOverMenu();
                }
            }
        }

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
            float shakeX = _shakeTime > 0f ? MathF.Sin(_visualTime * 88f) * 7f * (_shakeTime / 0.4f) : 0f;
            float shakeY = _shakeTime > 0f ? MathF.Cos(_visualTime * 71f) * 5f * (_shakeTime / 0.4f) : 0f;
            float boardX = BoardX + shakeX;
            float boardY = BoardY + shakeY;
            ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 18, 12, 255));
            ui.Rect(boardX, boardY, SnakeGame.GridWidth * SnakeGame.CellSize, SnakeGame.GridHeight * SnakeGame.CellSize,
                new Color(16, 38, 24, 255));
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

            ui.Outline(boardX, boardY, SnakeGame.GridWidth * SnakeGame.CellSize, SnakeGame.GridHeight * SnakeGame.CellSize,
                3f, new Color(110, 190, 120, 255));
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

            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.4f);
                ui.Text(_popupText, boardX + _game.Food.X * SnakeGame.CellSize, boardY - 26f - (0.7f - _popupTime) * 26f,
                    new Color(255, 238, 154, (int) (255 * alpha)), 1.2f, UiTextAlign.Center);
            }

            ui.Text("SCORE " + _game.Score, 20f, 18f, new Color(230, 240, 220, 255), 1.4f);
            ui.Text("BEST " + _game.BestScore, 1260f, 18f, new Color(250, 214, 120, 255), 1.4f, UiTextAlign.Right);
            ui.Text("WASD / ARROWS  •  ESC PAUSE", 640f, 672f, new Color(150, 182, 158, 255), 1.2f, UiTextAlign.Center);

            if (_game.Screen == SnakeScreen.Menu)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(4, 10, 8, 210));
                if (_logo != null)
                {
                    ui.Image(_logo, 550f, 72f, 180f, 180f);
                }

                ui.Text("SNAKE", 640f, 56f, new Color(140, 230, 140, 255), 4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 420f, "MAIN MENU");
            }
            else if (_game.Screen == SnakeScreen.Paused)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == SnakeScreen.GameOver)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 170));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Final score: " + _game.Score, 640f, 560f, new Color(235, 230, 180, 255), 1.4f, UiTextAlign.Center);
            }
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
                SnakeGame.CellSize - 2f + pulse * 4f, 2f, new Color(255, 170, 100, (int) (110 + 100 * pulse)));
            ui.Rect(x + 5f, y + 5f, SnakeGame.CellSize - 10f, SnakeGame.CellSize - 10f, new Color(240, 84, 68, 255));
            ui.Rect(x + 9f, y + 9f, 6f, 6f, new Color(255, 214, 140, 255));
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
                Color color = i == 0
                    ? new Color(170, 245, 120, 255)
                    : new Color(70 - Math.Min(35, i), 190 - Math.Min(80, i * 2), 90, 255);
                ui.Rect(x + 2f, y + 2f, SnakeGame.CellSize - 4f, SnakeGame.CellSize - 4f, color);
                if (i == 0)
                {
                    float glow = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 6f);
                    ui.Outline(x - glow * 2f, y - glow * 2f, SnakeGame.CellSize + glow * 4f,
                        SnakeGame.CellSize + glow * 4f, 2f, new Color(210, 255, 170, (int) (80 + 80 * glow)));
                    ui.Rect(x + 7f, y + 8f, 5f, 5f, new Color(16, 38, 24, 255));
                    ui.Rect(x + 20f, y + 8f, 5f, 5f, new Color(16, 38, 24, 255));
                }
            }
        }
    }
}
