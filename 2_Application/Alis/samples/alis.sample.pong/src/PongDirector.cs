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
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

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

        /// <summary>Gets the pure simulation instance.</summary>
        public PongGame Game => _game;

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
            HandleMenuPointer();
            if (_game.Screen == PongScreen.Playing)
            {
                _game.Update(deltaTime, _leftUp, _leftDown, _rightUp, _rightDown);
            }
        }

        /// <summary>Handles keyboard input for menus and paddles.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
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

            float leftX = PongGame.FieldLeft + 30f - PongGame.PaddleWidth * 0.5f;
            float rightX = PongGame.FieldRight - 30f - PongGame.PaddleWidth * 0.5f;
            DrawPaddle(ui, leftX, _game.LeftPaddleY, new Color(80, 210, 255, 255));
            DrawPaddle(ui, rightX, _game.RightPaddleY, new Color(255, 130, 90, 255));
            ui.Rect(_game.BallX - PongGame.BallSize * 0.5f, _game.BallY - PongGame.BallSize * 0.5f,
                PongGame.BallSize, PongGame.BallSize, new Color(255, 248, 220, 255));
            ui.Text(_game.LeftScore.ToString(), 204f, 26f, new Color(130, 220, 255, 255), 3f, UiTextAlign.Center);
            ui.Text(_game.RightScore.ToString(), 1076f, 26f, new Color(255, 160, 120, 255), 3f, UiTextAlign.Center);
            ui.Text("W / S", 320f, 660f, new Color(160, 180, 205, 255), 1.2f, UiTextAlign.Center);
            ui.Text(_game.TwoPlayers ? "UP / DOWN" : "CPU", 960f, 660f, new Color(160, 180, 205, 255), 1.2f, UiTextAlign.Center);
            ui.Text("ESC PAUSE", 640f, 660f, new Color(130, 145, 170, 255), 1.2f, UiTextAlign.Center);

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
