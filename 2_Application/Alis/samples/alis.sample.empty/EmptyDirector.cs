// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmptyDirector.cs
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

namespace Alis.Sample.Empty
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the starter arcade sample.
    /// </summary>
    public sealed class EmptyDirector : ImmediateModeGame
    {
        private readonly EmptyGame _game = new EmptyGame();
        private AudioSource _music;
        private Image _icon;
        private bool _left;
        private bool _right;

        /// <summary>Gets the pure game simulation.</summary>
        public EmptyGame Game => _game;

        /// <summary>Loads the sample assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("app.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 50f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the game and pointer menus.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            HandlePointer();
            _game.Update(deltaTime, _left, _right);
        }

        /// <summary>Handles keys for menus and player movement.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovementFlags(key, true);
            switch (_game.Screen)
            {
                case EmptyScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    break;
                case EmptyScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case EmptyScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case EmptyScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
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
            UpdateMovementFlags(key, true);
        }

        /// <summary>Clears movement flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovementFlags(key, false);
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

        private void UpdateMovementFlags(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _left = down;
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _right = down;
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
            if (_game.MainMenu.SelectedItem == "Play")
            {
                _game.StartGame();
            }
            else if (_game.MainMenu.SelectedItem == "Quit")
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
            if (_game.GameOverMenu.SelectedItem == "Play Again")
            {
                _game.StartGame();
            }
            else if (_game.GameOverMenu.SelectedItem == "Main Menu")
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
            if (_game.Screen == EmptyScreen.Menu)
            {
                TryPointerMenu(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == EmptyScreen.Paused)
            {
                TryPointerMenu(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == EmptyScreen.GameOver)
            {
                TryPointerMenu(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
        }

        private static void TryPointerMenu(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>Draws the starter game and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(10, 16, 30, 255));
            ui.Rect(0f, 0f, EmptyGame.DesignWidth, 80f, new Color(18, 30, 58, 255));
            ui.Rect(0f, 640f, EmptyGame.DesignWidth, 80f, new Color(18, 30, 58, 255));
            DrawStars(ui);
            DrawItems(ui);
            DrawPlayer(ui);
            ui.Text("SCORE " + _game.Score, 24f, 24f, new Color(235, 240, 250, 255), 1.4f);
            ui.Text("LIVES " + _game.Lives, 1256f, 24f, new Color(255, 150, 150, 255), 1.4f, UiTextAlign.Right);
            ui.Text("A / D or LEFT / RIGHT to move  •  ESC pause", 640f, 676f, new Color(150, 175, 210, 255), 1.2f, UiTextAlign.Center);

            if (_game.Screen == EmptyScreen.Menu)
            {
                ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(4, 8, 18, 210));
                if (_icon != null)
                {
                    ui.Image(_icon, 548f, 82f, 184f, 184f);
                }

                ui.Text("ALIS STARTER", 640f, 54f, new Color(255, 220, 120, 255), 4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == EmptyScreen.Paused)
            {
                ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == EmptyScreen.GameOver)
            {
                ui.Rect(0f, 0f, EmptyGame.DesignWidth, EmptyGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(240, 225, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        private static void DrawStars(UiBatch ui)
        {
            for (int i = 0; i < 26; i++)
            {
                float x = (i * 197f + 43f) % 1240f + 20f;
                float y = (i * 113f + 71f) % 520f + 36f;
                ui.Rect(x, y, 2f, 2f, new Color(130, 160, 210, 160));
            }
        }

        private void DrawItems(UiBatch ui)
        {
            for (int i = 0; i < _game.Items.Count; i++)
            {
                EmptyItem item = _game.Items[i];
                float half = item.Size * 0.5f;
                if (item.IsStar)
                {
                    ui.Rect(item.X - half * 0.55f, item.Y - half, item.Size * 0.55f, item.Size, new Color(255, 214, 92, 255));
                    ui.Rect(item.X - half, item.Y - half * 0.55f, item.Size, item.Size * 0.55f, new Color(255, 214, 92, 255));
                }
                else
                {
                    ui.Rect(item.X - half, item.Y - half, item.Size, item.Size, new Color(226, 78, 78, 255));
                    ui.Rect(item.X - half + 7f, item.Y - half + 7f, 10f, 10f, new Color(255, 170, 150, 255));
                }
            }
        }

        private void DrawPlayer(UiBatch ui)
        {
            float half = EmptyGame.PlayerSize * 0.5f;
            if (_icon != null)
            {
                ui.Image(_icon, _game.PlayerX - half, EmptyGame.PlayerY - half, EmptyGame.PlayerSize, EmptyGame.PlayerSize);
            }
            else
            {
                ui.Rect(_game.PlayerX - half, EmptyGame.PlayerY - half, EmptyGame.PlayerSize, EmptyGame.PlayerSize,
                    new Color(110, 200, 255, 255));
            }
        }
    }
}
