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

        private sealed class PongParticle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Vx { get; set; }
            public float Vy { get; set; }
            public float Age { get; set; }
            public float Duration { get; set; }
            public float Size { get; set; }
            public Color Color { get; set; }
            public bool Ring { get; set; }
            public bool Trail { get; set; }
        }

        /// <summary>Gets the pure simulation instance.</summary>
        public PongGame Game => _game;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static PongDirector()
        {
            SampleLocalization.Initialize(typeof(PongDirector).Assembly);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Loads the Pong assets and starts the soundtrack.</summary>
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

        /// <summary>Updates the match and menu pointer interaction.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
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
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == PongScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(logical.X, logical.Y, 640f, 300f);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMainMenu();
                }
            }
            else if (_game.Screen == PongScreen.Paused)
            {
                int hit = _game.PauseMenu.HitTest(logical.X, logical.Y, 640f, 280f);
                if (hit >= 0)
                {
                    _game.PauseMenu.Select(hit);
                    ActivatePauseMenu();
                }
            }
            else if (_game.Screen == PongScreen.GameOver)
            {
                int hit = _game.GameOverMenu.HitTest(logical.X, logical.Y, 640f, 320f);
                if (hit >= 0)
                {
                    _game.GameOverMenu.Select(hit);
                    ActivateGameOverMenu();
                }
            }
        }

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
            ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 10, 20, 255));
            ui.Rect(PongGame.FieldLeft, PongGame.FieldTop, PongGame.FieldRight - PongGame.FieldLeft,
                PongGame.FieldBottom - PongGame.FieldTop, new Color(15, 24, 42, 255));
            ui.Outline(PongGame.FieldLeft, PongGame.FieldTop, PongGame.FieldRight - PongGame.FieldLeft,
                PongGame.FieldBottom - PongGame.FieldTop, 3f, new Color(90, 170, 230, 255));
            for (float y = PongGame.FieldTop + 14f; y < PongGame.FieldBottom - 14f; y += 34f)
            {
                ui.Rect(638f, y, 4f, 18f, new Color(60, 110, 160, 200));
            }

            if (_game.Screen == PongScreen.Menu)
            {
                DrawMenu(ui);
                return;
            }

            float shakeX = _shakeTime > 0f ? MathF.Sin(_visualTime) * 6f * (_shakeTime / 0.32f) : 0f;
            float shakeY = _shakeTime > 0f ? MathF.Cos(_visualTime * 1.3f) * 4f * (_shakeTime / 0.32f) : 0f;
            float leftX = PongGame.FieldLeft + 30f - PongGame.PaddleWidth * 0.5f;
            float rightX = PongGame.FieldRight - 30f - PongGame.PaddleWidth * 0.5f;
            DrawPaddle(ui, leftX + shakeX, _game.LeftPaddleY + shakeY, new Color(80, 210, 255, 255));
            DrawPaddle(ui, rightX + shakeX, _game.RightPaddleY + shakeY, new Color(255, 130, 90, 255));
            DrawParticles(ui);
            float ballGlow = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 7f);
            ui.Outline(_game.BallX - PongGame.BallSize * 0.5f - 4f - ballGlow * 2f + shakeX,
                _game.BallY - PongGame.BallSize * 0.5f - 4f - ballGlow * 2f + shakeY,
                PongGame.BallSize + 8f + ballGlow * 4f, PongGame.BallSize + 8f + ballGlow * 4f, 2f,
                new Color(255, 238, 170, 110));
            ui.Rect(_game.BallX - PongGame.BallSize * 0.5f + shakeX, _game.BallY - PongGame.BallSize * 0.5f + shakeY,
                PongGame.BallSize, PongGame.BallSize, new Color(255, 248, 220, 255));
            ui.Text(_game.LeftScore.ToString(), 204f, 26f, new Color(130, 220, 255, 255), 3f, UiTextAlign.Center);
            ui.Text(_game.RightScore.ToString(), 1076f, 26f, new Color(255, 160, 120, 255), 3f, UiTextAlign.Center);
            ui.Text("W / S", 320f, 660f, new Color(160, 180, 205, 255), 1.2f, UiTextAlign.Center);
            ui.Text(_game.TwoPlayers ? "UP / DOWN" : "CPU", 960f, 660f, new Color(160, 180, 205, 255), 1.2f, UiTextAlign.Center);
            ui.Text("ESC PAUSE", 640f, 660f, new Color(130, 145, 170, 255), 1.2f, UiTextAlign.Center);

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

            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.2f);
                ui.Text(_popupText, 640f, 142f - (0.85f - _popupTime) * 26f,
                    new Color(255, 238, 176, (int) (255 * alpha)), 1.5f, UiTextAlign.Center);
            }

            if (_game.Screen == PongScreen.Paused)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 150));
                _game.PauseMenu.Draw(ui, 640f, 280f, "PAUSED");
            }
            else if (_game.Screen == PongScreen.GameOver)
            {
                ui.Rect(0f, 0f, 1280f, 720f, new Color(0, 0, 0, 170));
                _game.GameOverMenu.Draw(ui, 640f, 320f, _game.WinnerText);
            }
        }

        /// <summary>
        /// Draws the menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenu(UiBatch ui)
        {
            if (_logo != null)
            {
                ui.Image(_logo, 560f, 92f, 160f, 160f);
            }

            ui.Text("PONG", 640f, 68f, new Color(255, 224, 130, 255), 4f, UiTextAlign.Center);
            ui.Text("Classic arcade tennis", 640f, 262f, new Color(170, 195, 220, 255), 1.5f, UiTextAlign.Center);
            _game.MainMenu.Draw(ui, 640f, 310f, "MAIN MENU");
            ui.Text("W/S or UP/DOWN to select, ENTER to confirm", 640f, 670f, new Color(150, 170, 195, 255), 1.2f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the paddle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="centerY">The center</param>
        /// <param name="color">The color</param>
        private static void DrawPaddle(UiBatch ui, float x, float centerY, Color color)
        {
            ui.Rect(x, centerY - PongGame.PaddleHeight * 0.5f, PongGame.PaddleWidth, PongGame.PaddleHeight, color);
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
