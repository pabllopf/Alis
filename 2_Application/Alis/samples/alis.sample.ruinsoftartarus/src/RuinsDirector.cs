// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RuinsDirector.cs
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

namespace Alis.Sample.RuinsOfTartarus
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Ruins of Tartarus sample.
    /// </summary>
    public sealed class RuinsDirector : ImmediateModeGame
    {
        /// <summary>
        /// The ruins game
        /// </summary>
        private readonly RuinsGame _game = new RuinsGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The background
        /// </summary>
        private Image _backgroundA;
        /// <summary>
        /// The background
        /// </summary>
        private Image _backgroundB;
        /// <summary>
        /// The floor
        /// </summary>
        private Image _floor;
        /// <summary>
        /// The wall
        /// </summary>
        private Image _wall;
        /// <summary>
        /// The player
        /// </summary>
        private Image _player;
        /// <summary>
        /// The enemy
        /// </summary>
        private Image _enemy;
        /// <summary>
        /// The bullet
        /// </summary>
        private Image _bullet;
        /// <summary>
        /// The coin
        /// </summary>
        private Image _coin;
        /// <summary>
        /// The heart
        /// </summary>
        private Image _heart;
        /// <summary>
        /// The menu icon
        /// </summary>
        private Image _menuIcon;
        /// <summary>
        /// The up
        /// </summary>
        private bool _up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
        /// <summary>
        /// The animation time
        /// </summary>
        private float _animationTime;

        /// <summary>Gets the pure game simulation.</summary>
        public RuinsGame Game => _game;

        /// <summary>Loads ruin assets and starts the ambient music.</summary>
        protected override void OnGameStart()
        {
            _backgroundA = TryLoadImage("Sprites/Background/Frame001.bmp");
            _backgroundB = TryLoadImage("Sprites/Background/Frame002.bmp");
            _floor = TryLoadImage("Sprites/Board/Floor/Floor-001.bmp");
            _wall = TryLoadImage("Sprites/Board/Wall/Wall-001.bmp");
            _player = TryLoadImage("Sprites/Players/Blacksmith-001/Blacksmith-001.bmp");
            _enemy = TryLoadImage("Sprites/Enemys/Mushroom-001.bmp");
            _bullet = TryLoadImage("Sprites/Bullets/Bullet-001.bmp");
            _coin = TryLoadImage("Sprites/Items/Coin-001.bmp");
            _heart = TryLoadImage("Sprites/Items/Heart-001.bmp");
            _menuIcon = TryLoadImage("Sprites/Icons/Players/Default-Icon-Player.bmp");
            _music = CreateAudioSource("Sounds/Menu-001.wav", true, 40f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the arena simulation and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            HandlePointer();
            int beforeScore = _game.Score;
            int beforeHealth = _game.Health;
            float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
            float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
            _game.Update(deltaTime, moveX, moveY);
            if (_game.Health < beforeHealth)
            {
                PlaySound("Sounds/Hit-002.wav", 70f);
            }
            else if (_game.Score > beforeScore && _game.Screen == RuinsScreen.Playing)
            {
                PlaySound("Sounds/Take-001.wav", 55f);
            }
        }

        /// <summary>Handles keyboard input for menus and arena controls.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case RuinsScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case RuinsScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        if (_game.TryShoot())
                        {
                            PlaySound("Sounds/Hit-001.wav", 45f);
                        }
                    }

                    break;
                case RuinsScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case RuinsScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case RuinsScreen.Victory:
                    NavigateOrActivate(key, _game.VictoryMenu, ActivateVictoryMenu);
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

        /// <summary>Stops music playback on exit.</summary>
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
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _up = down;
            }
            else if (key == ConsoleKey.S || key == ConsoleKey.DownArrow)
            {
                _down = down;
            }
            else if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _left = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _right = down;
            }
        }

        /// <summary>
        /// Navigates the or activate using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        /// <param name="activate">The activate</param>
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

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Enter Ruins")
            {
                _game.StartGame();
                PlaySound("Sounds/Accept-001.wav", 55f);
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
                PlaySound("Sounds/Accept-001.wav", 55f);
            }
            else if (item == "Restart")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlaySound("Sounds/Cancel-001.wav", 50f);
            }
        }

        /// <summary>
        /// Activates the game over menu
        /// </summary>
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

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            string item = _game.VictoryMenu.SelectedItem;
            if (item == "Enter Again")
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
            if (_game.Screen == RuinsScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == RuinsScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == RuinsScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == RuinsScreen.Victory)
            {
                TryPointer(_game.VictoryMenu, point, 360f, ActivateVictoryMenu);
            }
        }

        /// <summary>
        /// Tries the pointer using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="point">The point</param>
        /// <param name="topY">The top</param>
        /// <param name="activate">The activate</param>
        private static void TryPointer(UiMenu menu, Vector2F point, float topY, Action activate)
        {
            int hit = menu.HitTest(point.X, point.Y, 640f, topY);
            if (hit >= 0)
            {
                menu.Select(hit);
                activate();
            }
        }

        /// <summary>Draws the animated background, arena and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            Image background = ((int) (_animationTime * 2f) % 2 == 0) ? _backgroundA : _backgroundB;
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight);
            }

            ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(10, 10, 18, 150));
            DrawArena(ui);
            DrawPickups(ui);
            DrawShots(ui);
            DrawEnemies(ui);
            DrawPlayer(ui);
            ui.Text("WAVE " + _game.Wave + "/" + RuinsGame.FinalWave, 24f, 18f, new Color(255, 228, 140, 255), 1.35f);
            ui.Text("SCORE " + _game.Score, 640f, 18f, new Color(240, 244, 255, 255), 1.35f, UiTextAlign.Center);
            ui.Text("HEALTH " + _game.Health, 1256f, 18f, new Color(255, 160, 160, 255), 1.35f, UiTextAlign.Right);
            ui.Text("WASD / ARROWS MOVE  •  SPACE SHOOT  •  ESC PAUSE", 640f, 680f,
                new Color(200, 210, 230, 255), 1.1f, UiTextAlign.Center);

            if (_game.Screen == RuinsScreen.Menu)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(0, 0, 0, 150));
                if (_menuIcon != null)
                {
                    ui.Image(_menuIcon, 576f, 60f, 128f, 128f);
                }

                ui.Text("RUINS OF TARTARUS", 640f, 28f, new Color(255, 218, 150, 255), 3.6f, UiTextAlign.Center);
                ui.Text("Hold the ruins for five waves", 640f, 300f, new Color(220, 224, 238, 255), 1.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == RuinsScreen.Paused)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == RuinsScreen.GameOver)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "THE RUINS CLAIM YOU");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
            else if (_game.Screen == RuinsScreen.Victory)
            {
                ui.Rect(0f, 0f, RuinsGame.DesignWidth, RuinsGame.DesignHeight, new Color(0, 0, 0, 155));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "RUINS SECURED");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the arena using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawArena(UiBatch ui)
        {
            float width = RuinsGame.ArenaRight - RuinsGame.ArenaLeft;
            float height = RuinsGame.ArenaBottom - RuinsGame.ArenaTop;
            ui.Rect(RuinsGame.ArenaLeft, RuinsGame.ArenaTop, width, height, new Color(26, 28, 36, 255));
            if (_floor != null)
            {
                for (float y = RuinsGame.ArenaTop; y < RuinsGame.ArenaBottom; y += 54f)
                {
                    for (float x = RuinsGame.ArenaLeft; x < RuinsGame.ArenaRight; x += 54f)
                    {
                        ui.Image(_floor, x, y, Math.Min(54f, RuinsGame.ArenaRight - x),
                            Math.Min(54f, RuinsGame.ArenaBottom - y), new Color(140, 142, 154, 255));
                    }
                }
            }

            ui.Outline(RuinsGame.ArenaLeft, RuinsGame.ArenaTop, width, height, 3f, new Color(150, 170, 200, 255));
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                RuinsObstacle obstacle = _game.Obstacles[i];
                if (_wall != null)
                {
                    for (float x = 0f; x < obstacle.Width; x += 48f)
                    {
                        for (float y = 0f; y < obstacle.Height; y += 48f)
                        {
                            ui.Image(_wall, obstacle.X + x, obstacle.Y + y,
                                Math.Min(48f, obstacle.Width - x), Math.Min(48f, obstacle.Height - y));
                        }
                    }
                }
                else
                {
                    ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(100, 96, 110, 255));
                }
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayer(UiBatch ui)
        {
            if (_game.InvulnerableSeconds > 0f && ((int) (_animationTime * 12f) % 2 == 0))
            {
                return;
            }

            float x = _game.PlayerX - 34f;
            float y = _game.PlayerY - 34f;
            if (_player != null)
            {
                ui.Image(_player, x, y, 68f, 68f);
            }
            else
            {
                ui.Rect(x + 8f, y + 8f, 52f, 52f, new Color(120, 220, 255, 255));
            }
        }

        /// <summary>
        /// Draws the enemies using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEnemies(UiBatch ui)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                RuinsEnemy enemy = _game.Enemies[i];
                float x = enemy.X - 32f;
                float y = enemy.Y - 32f;
                if (_enemy != null)
                {
                    ui.Image(_enemy, x, y, 64f, 64f);
                }
                else
                {
                    ui.Rect(x + 8f, y + 8f, 48f, 48f, new Color(210, 110, 130, 255));
                }
            }
        }

        /// <summary>
        /// Draws the shots using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawShots(UiBatch ui)
        {
            for (int i = 0; i < _game.Shots.Count; i++)
            {
                RuinsShot shot = _game.Shots[i];
                if (_bullet != null)
                {
                    ui.Image(_bullet, shot.X - 10f, shot.Y - 10f, 20f, 20f, null,
                        (float) (Math.Atan2(shot.Vy, shot.Vx) * 180.0 / Math.PI));
                }
                else
                {
                    ui.Rect(shot.X - 5f, shot.Y - 5f, 10f, 10f, new Color(255, 230, 150, 255));
                }
            }
        }

        /// <summary>
        /// Draws the pickups using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPickups(UiBatch ui)
        {
            for (int i = 0; i < _game.Pickups.Count; i++)
            {
                RuinsPickup pickup = _game.Pickups[i];
                Image image = pickup.IsHeart ? _heart : _coin;
                if (image != null)
                {
                    ui.Image(image, pickup.X - 18f, pickup.Y - 18f, 36f, 36f);
                }
                else
                {
                    Color color = pickup.IsHeart ? new Color(255, 96, 120, 255) : new Color(255, 214, 90, 255);
                    ui.Rect(pickup.X - 12f, pickup.Y - 12f, 24f, 24f, color);
                }
            }
        }
    }
}
