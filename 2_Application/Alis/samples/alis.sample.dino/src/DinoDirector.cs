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
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Dino
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Dino endless-runner sample.
    /// </summary>
    public sealed class DinoDirector : ImmediateModeGame
    {
        private readonly DinoGame _game = new DinoGame();
        private AudioSource _music;
        private Image _icon;
        private Image _sheet;
        private float _groundScroll;

        /// <summary>Gets the pure game simulation.</summary>
        public DinoGame Game => _game;

        /// <summary>Loads the Dino assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("app.bmp");
            _sheet = TryLoadImage("dino_assets.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation and menu pointer input.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _groundScroll += (float) (_game.Speed * deltaTime);
            HandlePointer();
            _game.Update(deltaTime);
        }

        /// <summary>Handles keyboard controls for jumping, ducking and menus.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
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
                        _game.Jump();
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

        private void ActivateGameOverMenu()
        {
            string item = _game.GameOverMenu.SelectedItem;
            if (item == "Try Again")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        private void HandlePointer()
        {
            if (Context == null || !Context.Pointer.WasPressed(PointerButton.Left))
            {
                return;
            }

            Vector2F point = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
            if (_game.Screen == DinoScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == DinoScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == DinoScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
        }

        private static void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>Draws the runner scene and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(244, 244, 236, 255));
            ui.Rect(0f, 580f, DinoGame.DesignWidth, 6f, new Color(70, 76, 82, 255));
            float scroll = _groundScroll % 80f;
            for (float x = -scroll; x < DinoGame.DesignWidth; x += 80f)
            {
                ui.Line(x, 612f, x + 28f, 612f, 3f, new Color(160, 164, 170, 255));
                ui.Line(x + 38f, 642f, x + 52f, 642f, 2f, new Color(190, 194, 198, 255));
            }

            if (_sheet != null && _game.Screen == DinoScreen.Menu)
            {
                ui.ImageRegion(_sheet, 280f, 270f, 720f, 130f, 0f, 0f, 900f, 162f);
            }

            DrawObstacles(ui);
            DrawDino(ui);
            ui.Text("SCORE " + _game.Score, 24f, 22f, new Color(42, 48, 58, 255), 1.5f);
            ui.Text("BEST " + _game.BestScore, 1256f, 22f, new Color(72, 86, 104, 255), 1.5f, UiTextAlign.Right);
            ui.Text("SPACE / UP JUMP  •  DOWN DUCK  •  ESC PAUSE", 640f, 676f,
                new Color(86, 94, 102, 255), 1.2f, UiTextAlign.Center);

            if (_game.Screen == DinoScreen.Menu)
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(244, 244, 236, 220));
                if (_icon != null)
                {
                    ui.Image(_icon, 552f, 54f, 176f, 176f);
                }

                ui.Text("DINO RUN", 640f, 240f, new Color(54, 64, 76, 255), 4f, UiTextAlign.Center);
                ui.Text("Jump the cacti, duck the birds", 640f, 430f, new Color(86, 96, 108, 255), 1.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == DinoScreen.Paused)
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(255, 255, 255, 150));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == DinoScreen.GameOver)
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(255, 255, 255, 160));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(58, 68, 82, 255), 1.4f, UiTextAlign.Center);
            }
        }

        private void DrawDino(UiBatch ui)
        {
            float height = _game.IsDucking && _game.IsGrounded ? DinoGame.DinoDuckHeight : DinoGame.DinoHeight;
            float x = DinoGame.DinoX;
            float y = _game.DinoY - height;
            if (_icon != null)
            {
                ui.Image(_icon, x, y, DinoGame.DinoWidth, height);
            }
            else
            {
                ui.Rect(x, y, DinoGame.DinoWidth, height, new Color(58, 76, 68, 255));
                ui.Rect(x + DinoGame.DinoWidth - 16f, y + 10f, 7f, 7f, new Color(245, 245, 236, 255));
            }
        }

        private void DrawObstacles(UiBatch ui)
        {
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                DinoObstacle obstacle = _game.Obstacles[i];
                if (obstacle.IsBird)
                {
                    ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(92, 76, 64, 255));
                    ui.Rect(obstacle.X - 12f, obstacle.Y + 8f, 16f, 8f, new Color(120, 86, 62, 255));
                }
                else
                {
                    ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(52, 104, 64, 255));
                    ui.Rect(obstacle.X + 6f, obstacle.Y + 8f, 6f, obstacle.Height - 16f, new Color(76, 142, 86, 255));
                }
            }
        }
    }
}
