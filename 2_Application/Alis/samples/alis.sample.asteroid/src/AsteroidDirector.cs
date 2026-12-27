// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AsteroidDirector.cs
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

namespace Alis.Sample.Asteroid
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Asteroids sample.
    /// </summary>
    public sealed class AsteroidDirector : ImmediateModeGame
    {
        private readonly AsteroidGame _game = new AsteroidGame();
        private readonly Image[] _asteroidTextures = new Image[4];
        private AudioSource _music;
        private Image _ship;
        private bool _turnLeft;
        private bool _turnRight;
        private bool _thrust;

        /// <summary>Gets the pure game simulation.</summary>
        public AsteroidGame Game => _game;

        /// <summary>Loads asteroid assets and music.</summary>
        protected override void OnGameStart()
        {
            _ship = TryLoadImage("player.bmp");
            _asteroidTextures[0] = TryLoadImage("asteroid_0.bmp");
            _asteroidTextures[1] = TryLoadImage("asteroid_1.bmp");
            _asteroidTextures[2] = TryLoadImage("asteroid_2.bmp");
            _asteroidTextures[3] = TryLoadImage("asteroid_3.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates simulation, audio feedback and pointer menus.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            HandlePointer();
            AsteroidEvent before = _game.LastEvent;
            _game.Update(deltaTime, _turnLeft, _turnRight, _thrust);
            if (_game.LastEvent != AsteroidEvent.None && _game.LastEvent != before)
            {
                PlayEventSound(_game.LastEvent);
            }
        }

        /// <summary>Handles keys for menus and ship controls.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateControlFlags(key, true);
            switch (_game.Screen)
            {
                case AsteroidScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case AsteroidScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        if (_game.Fire())
                        {
                            PlayEventSound(AsteroidEvent.Fire);
                        }
                    }

                    break;
                case AsteroidScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case AsteroidScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps control flags synchronized while keys are held.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateControlFlags(key, true);
        }

        /// <summary>Clears control flags on release.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateControlFlags(key, false);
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

        private void UpdateControlFlags(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _turnLeft = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _turnRight = down;
            }
            else if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _thrust = down;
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
            if (_game.Screen == AsteroidScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == AsteroidScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == AsteroidScreen.GameOver)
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

        private void PlayEventSound(AsteroidEvent gameEvent)
        {
            switch (gameEvent)
            {
                case AsteroidEvent.Fire:
                    PlaySound("fire.wav", 65f);
                    break;
                case AsteroidEvent.Hit:
                    PlaySound("bangLarge.wav", 72f);
                    break;
                case AsteroidEvent.Damage:
                    PlaySound("extraShip.wav", 80f);
                    break;
                case AsteroidEvent.Wave:
                    PlaySound("saucerBig.wav", 60f);
                    break;
            }
        }

        /// <summary>Draws the starfield, ship, asteroids and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, new Color(4, 6, 16, 255));
            DrawStars(ui);
            if (_game.Screen == AsteroidScreen.Menu)
            {
                if (_ship != null)
                {
                    ui.Image(_ship, 604f, 128f, 72f, 96f, null, -90f);
                }

                ui.Text("ASTEROIDS", 640f, 62f, new Color(255, 228, 140, 255), 4f, UiTextAlign.Center);
                ui.Text("Rotate, thrust and blast the rocks", 640f, 270f, new Color(170, 200, 230, 255), 1.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
                return;
            }

            DrawBullets(ui);
            DrawAsteroids(ui);
            DrawShip(ui);
            ui.Text("SCORE " + _game.Score, 24f, 20f, new Color(240, 244, 255, 255), 1.4f);
            ui.Text("LIVES " + _game.Lives, 1256f, 20f, new Color(255, 160, 160, 255), 1.4f, UiTextAlign.Right);
            ui.Text("WAVE " + _game.Wave, 640f, 20f, new Color(170, 220, 255, 255), 1.4f, UiTextAlign.Center);
            ui.Text("A/D ROTATE  •  W THRUST  •  SPACE FIRE  •  ESC PAUSE", 640f, 686f,
                new Color(145, 168, 196, 255), 1.1f, UiTextAlign.Center);
            if (_game.Screen == AsteroidScreen.Paused)
            {
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == AsteroidScreen.GameOver)
            {
                ui.Rect(0f, 0f, AsteroidGame.DesignWidth, AsteroidGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        private static void DrawStars(UiBatch ui)
        {
            for (int i = 0; i < 70; i++)
            {
                float x = (i * 173f + 29f) % 1260f + 10f;
                float y = (i * 97f + 41f) % 700f + 10f;
                float size = i % 7 == 0 ? 3f : 2f;
                ui.Rect(x, y, size, size, new Color(170, 190, 225, 150));
            }
        }

        private void DrawBullets(UiBatch ui)
        {
            for (int i = 0; i < _game.Bullets.Count; i++)
            {
                AsteroidBullet bullet = _game.Bullets[i];
                ui.Rect(bullet.X - 3f, bullet.Y - 3f, 6f, 6f, new Color(255, 246, 170, 255));
            }
        }

        private void DrawAsteroids(UiBatch ui)
        {
            for (int i = 0; i < _game.Asteroids.Count; i++)
            {
                AsteroidEntity asteroid = _game.Asteroids[i];
                Image texture = _asteroidTextures[asteroid.Variant % 4];
                float x = asteroid.X - asteroid.Size * 0.5f;
                float y = asteroid.Y - asteroid.Size * 0.5f;
                if (texture != null)
                {
                    ui.Image(texture, x, y, asteroid.Size, asteroid.Size, null, asteroid.Rotation);
                }
                else
                {
                    ui.Rect(x, y, asteroid.Size, asteroid.Size, new Color(170, 160, 140, 255));
                }
            }
        }

        private void DrawShip(UiBatch ui)
        {
            if (_game.InvulnerableSeconds > 0f && ((int) (_game.Elapsed * 12f) % 2 == 0))
            {
                return;
            }

            float x = _game.ShipX - 25f;
            float y = _game.ShipY - 34f;
            if (_ship != null)
            {
                ui.Image(_ship, x, y, 50f, 68f, null, _game.ShipRotation + 90f);
            }
            else
            {
                ui.Rect(x, y, 50f, 68f, new Color(110, 210, 255, 255));
            }
        }
    }
}
