// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EggDirector.cs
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

namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Egg catcher sample.
    /// </summary>
    public sealed class EggDirector : ImmediateModeGame
    {
        private readonly EggGame _game = new EggGame();
        private AudioSource _music;
        private Image _logo;
        private Image _pan;
        private Image _egg;
        private Image _yolk;
        private Image _white;
        private Image _glass;
        private bool _left;
        private bool _right;

        /// <summary>Gets the pure game simulation.</summary>
        public EggGame Game => _game;

        /// <summary>Loads sample assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _logo = TryLoadImage("app.bmp");
            _pan = TryLoadImage("sarten.bmp");
            _egg = TryLoadImage("egg.bmp");
            _yolk = TryLoadImage("yema.bmp");
            _white = TryLoadImage("clara.bmp");
            _glass = TryLoadImage("vitro.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 48f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates simulation and menu pointer input.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            HandlePointer();
            int beforeScore = _game.Score;
            int beforeLives = _game.Lives;
            EggItemKind? beforeLast = _game.LastCatch;
            _game.Update(deltaTime, _left, _right);
            if (beforeLast != _game.LastCatch)
            {
                if (_game.LastCatch == EggItemKind.Glass)
                {
                    PlaySound("bangLarge.wav", 80f);
                }
                else if (_game.LastCatch == EggItemKind.Yolk)
                {
                    PlaySound("extraShip.wav", 70f);
                }
                else if (_game.LastCatch.HasValue)
                {
                    PlaySound("fire.wav", 65f);
                }
            }

            if (beforeScore != _game.Score || beforeLives != _game.Lives)
            {
                LastCatchSound = _game.LastCatch;
            }
        }

        /// <summary>Gets the last catch kind mirrored for presentation effects.</summary>
        public EggItemKind? LastCatchSound { get; private set; }

        /// <summary>Handles keyboard input for menus and pan movement.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case EggScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case EggScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case EggScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case EggScreen.GameOver:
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
            UpdateMovement(key, true);
        }

        /// <summary>Clears movement flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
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

        private void UpdateMovement(ConsoleKey key, bool down)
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
            if (item == "Play Again")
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
            if (_game.Screen == EggScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == EggScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == EggScreen.GameOver)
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

        /// <summary>Draws the catcher scene and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(46, 26, 24, 255));
            ui.Rect(0f, 0f, EggGame.DesignWidth, 78f, new Color(82, 46, 38, 255));
            ui.Rect(0f, 660f, EggGame.DesignWidth, 60f, new Color(28, 16, 16, 255));
            DrawItems(ui);
            DrawPan(ui);
            ui.Text("SCORE " + _game.Score, 24f, 22f, new Color(255, 242, 214, 255), 1.4f);
            ui.Text("LIVES " + _game.Lives, 1256f, 22f, new Color(255, 170, 150, 255), 1.4f, UiTextAlign.Right);
            ui.Text("A / D or LEFT / RIGHT to catch  •  ESC pause", 640f, 670f, new Color(238, 206, 176, 255), 1.2f, UiTextAlign.Center);

            if (_game.Screen == EggScreen.Menu)
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(0, 0, 0, 160));
                if (_logo != null)
                {
                    ui.Image(_logo, 548f, 70f, 184f, 184f);
                }

                ui.Text("THE EGG", 640f, 44f, new Color(255, 226, 148, 255), 4f, UiTextAlign.Center);
                ui.Text("Catch eggs, yolks and whites. Avoid glass.", 640f, 430f, new Color(238, 214, 184, 255), 1.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == EggScreen.Paused)
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == EggScreen.GameOver)
            {
                ui.Rect(0f, 0f, EggGame.DesignWidth, EggGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "KITCHEN CLOSED");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 190, 255), 1.4f, UiTextAlign.Center);
            }
        }

        private void DrawPan(UiBatch ui)
        {
            float x = _game.PanX - EggGame.PanWidth * 0.5f;
            float y = EggGame.PanY - EggGame.PanHeight * 0.5f;
            if (_pan != null)
            {
                ui.Image(_pan, x, y, EggGame.PanWidth, EggGame.PanHeight);
            }
            else
            {
                ui.Rect(x, y, EggGame.PanWidth, EggGame.PanHeight, new Color(120, 130, 145, 255));
            }
        }

        private void DrawItems(UiBatch ui)
        {
            for (int i = 0; i < _game.Items.Count; i++)
            {
                EggItem item = _game.Items[i];
                Image texture = TextureFor(item.Kind);
                float x = item.X - item.Size * 0.5f;
                float y = item.Y - item.Size * 0.5f;
                Color? tint = item.Kind == EggItemKind.Glass ? new Color(255, 150, 150, 255) : (Color?) null;
                if (texture != null)
                {
                    ui.Image(texture, x, y, item.Size, item.Size, tint);
                }
                else
                {
                    Color fallback = item.Kind == EggItemKind.Glass ? new Color(255, 110, 110, 255) :
                        item.Kind == EggItemKind.Yolk ? new Color(255, 205, 60, 255) : new Color(255, 240, 215, 255);
                    ui.Rect(x, y, item.Size, item.Size, fallback);
                }
            }
        }

        private Image TextureFor(EggItemKind kind)
        {
            switch (kind)
            {
                case EggItemKind.Egg:
                    return _egg;
                case EggItemKind.Yolk:
                    return _yolk;
                case EggItemKind.White:
                    return _white;
                default:
                    return _glass;
            }
        }
    }
}
