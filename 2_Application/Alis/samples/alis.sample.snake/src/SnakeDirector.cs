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
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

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

        /// <summary>Gets the pure simulation instance.</summary>
        public SnakeGame Game => _game;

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
            HandlePointer();
            _game.Update(deltaTime);
        }

        /// <summary>Handles keyboard navigation and movement input.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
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

        /// <summary>Draws the board, HUD and menus in logical design coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, 1280f, 720f, new Color(8, 18, 12, 255));
            ui.Rect(BoardX, BoardY, SnakeGame.GridWidth * SnakeGame.CellSize, SnakeGame.GridHeight * SnakeGame.CellSize,
                new Color(16, 38, 24, 255));
            for (int x = 0; x <= SnakeGame.GridWidth; x++)
            {
                ui.Line(BoardX + x * SnakeGame.CellSize, BoardY, BoardX + x * SnakeGame.CellSize,
                    BoardY + SnakeGame.GridHeight * SnakeGame.CellSize, 1f, new Color(28, 62, 38, 180));
            }

            for (int y = 0; y <= SnakeGame.GridHeight; y++)
            {
                ui.Line(BoardX, BoardY + y * SnakeGame.CellSize, BoardX + SnakeGame.GridWidth * SnakeGame.CellSize,
                    BoardY + y * SnakeGame.CellSize, 1f, new Color(28, 62, 38, 180));
            }

            ui.Outline(BoardX, BoardY, SnakeGame.GridWidth * SnakeGame.CellSize, SnakeGame.GridHeight * SnakeGame.CellSize,
                3f, new Color(110, 190, 120, 255));
            DrawFood(ui);
            DrawSnake(ui);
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
        private void DrawFood(UiBatch ui)
        {
            float x = BoardX + _game.Food.X * SnakeGame.CellSize;
            float y = BoardY + _game.Food.Y * SnakeGame.CellSize;
            ui.Rect(x + 5f, y + 5f, SnakeGame.CellSize - 10f, SnakeGame.CellSize - 10f, new Color(240, 84, 68, 255));
            ui.Rect(x + 9f, y + 9f, 6f, 6f, new Color(255, 214, 140, 255));
        }

        /// <summary>
        /// Draws the snake using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSnake(UiBatch ui)
        {
            for (int i = 0; i < _game.Snake.Count; i++)
            {
                SnakePoint point = _game.Snake[i];
                float x = BoardX + point.X * SnakeGame.CellSize;
                float y = BoardY + point.Y * SnakeGame.CellSize;
                Color color = i == 0
                    ? new Color(170, 245, 120, 255)
                    : new Color(70 - Math.Min(35, i), 190 - Math.Min(80, i * 2), 90, 255);
                ui.Rect(x + 2f, y + 2f, SnakeGame.CellSize - 4f, SnakeGame.CellSize - 4f, color);
                if (i == 0)
                {
                    ui.Rect(x + 7f, y + 8f, 5f, 5f, new Color(16, 38, 24, 255));
                    ui.Rect(x + 20f, y + 8f, 5f, 5f, new Color(16, 38, 24, 255));
                }
            }
        }
    }
}
