// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:InefableDirector.cs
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

namespace Alis.Sample.Inefable
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Inefable dungeon wave sample.
    /// </summary>
    public sealed class InefableDirector : ImmediateModeGame
    {
        /// <summary>
        /// The inefable game
        /// </summary>
        private readonly InefableGame _game = new InefableGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The menu background
        /// </summary>
        private Image _menuBackground;
        /// <summary>
        /// The floor
        /// </summary>
        private Image _floor;
        /// <summary>
        /// The wall left
        /// </summary>
        private Image _wallLeft;
        /// <summary>
        /// The wall right
        /// </summary>
        private Image _wallRight;
        /// <summary>
        /// The player
        /// </summary>
        private Image _player;
        /// <summary>
        /// The enemy frames
        /// </summary>
        private Image[] _enemyFrames;
        /// <summary>
        /// The coin
        /// </summary>
        private Image _coin;
        /// <summary>
        /// The heart
        /// </summary>
        private Image _heart;
        /// <summary>
        /// The projectile
        /// </summary>
        private Image _projectile;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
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
        public InefableGame Game => _game;

        /// <summary>Loads dungeon assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _menuBackground = TryLoadImage("Sprites/UI/Background/Draw001.bmp");
            _floor = TryLoadImage("Sprites/Dungeons/Landlord/Board/Floor/Floor.bmp");
            _wallLeft = TryLoadImage("Sprites/Dungeons/Landlord/Board/WallLeft/WallL.bmp");
            _wallRight = TryLoadImage("Sprites/Dungeons/Landlord/Board/WallRight/WallR.bmp");
            _player = TryLoadImage("Sprites/Players/Allard/Allard.bmp");
            _enemyFrames = new[]
            {
                TryLoadImage("Sprites/Enemys/Blob/Idle/IdleRight.bmp"),
                TryLoadImage("Sprites/Enemys/Skeleton/Idle/IdleRight.bmp"),
                TryLoadImage("Sprites/Enemys/Witch/Idle/IdleRight.bmp")
            };
            _coin = TryLoadImage("Sprites/Items/Coin-001/Coin-001.bmp");
            _heart = TryLoadImage("Sprites/Items/Heart-001/Heart-001.bmp");
            _projectile = TryLoadImage("Sprites/Projectiles/RedBall.bmp");
            _icon = TryLoadImage("Icon/app.bmp");
            _music = CreateAudioSource("Sounds/Effect/Extra/RetroUseItem.wav", true, 35f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates simulation, events and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            HandlePointer();
            float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
            float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
            InefableEvent before = _game.LastEvent;
            _game.Update(deltaTime, moveX, moveY);
            if (_game.LastEvent != InefableEvent.None && _game.LastEvent != before)
            {
                PlayEvent(_game.LastEvent);
            }
        }

        /// <summary>Handles keyboard input for menus and dungeon controls.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case InefableScreen.Menu:
                    Navigate(key, _game.MainMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateMainMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case InefableScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        _game.TryShoot();
                    }

                    break;
                case InefableScreen.Paused:
                    Navigate(key, _game.PauseMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivatePauseMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case InefableScreen.GameOver:
                    Navigate(key, _game.GameOverMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateGameOverMenu();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case InefableScreen.Victory:
                    Navigate(key, _game.VictoryMenu);
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateVictoryMenu();
                    }
                    else if (key == ConsoleKey.Escape)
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

        /// <summary>Stops music on exit.</summary>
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
        /// Navigates the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="menu">The menu</param>
        private static void Navigate(ConsoleKey key, UiMenu menu)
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
            if (item == "Enter Dungeon")
            {
                _game.StartGame();
                PlaySound("Sounds/Effect/MainMenu/Accept.wav", 60f);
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
                PlaySound("Sounds/Effect/PauseMenu/Accept.wav", 60f);
            }
            else if (item == "Restart")
            {
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
                PlaySound("Sounds/Effect/PauseMenu/Cancel.wav", 55f);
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
            if (item == "Delve Again")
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
            if (_game.Screen == InefableScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == InefableScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == InefableScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == InefableScreen.Victory)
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

        /// <summary>
        /// Plays the event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        private void PlayEvent(InefableEvent gameEvent)
        {
            if (gameEvent == InefableEvent.Pickup)
            {
                PlaySound("Sounds/Effect/Extra/TakeCoin.wav", 55f);
            }
            else if (gameEvent == InefableEvent.Damage)
            {
                PlaySound("Sounds/Effect/Extra/TimeBomb.wav", 65f);
            }
            else if (gameEvent == InefableEvent.Wave || gameEvent == InefableEvent.Victory)
            {
                PlaySound("Sounds/Effect/MainMenu/Accept.wav", 55f);
            }
        }

        /// <summary>Draws the arena, actors, HUD and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(8, 10, 16, 255));
            DrawArena(ui);
            DrawPickups(ui);
            DrawShots(ui);
            DrawEnemies(ui);
            DrawPlayer(ui);
            ui.Text("WAVE " + _game.Wave + "/" + InefableGame.TotalWaves, 24f, 18f, new Color(255, 228, 140, 255), 1.35f);
            ui.Text("SCORE " + _game.Score, 640f, 18f, new Color(240, 244, 255, 255), 1.35f, UiTextAlign.Center);
            ui.Text("HEALTH " + _game.Health, 1256f, 18f, new Color(255, 150, 150, 255), 1.35f, UiTextAlign.Right);
            ui.Text("WASD / ARROWS MOVE  •  SPACE SHOOT  •  ESC PAUSE", 640f, 682f,
                new Color(150, 174, 204, 255), 1.1f, UiTextAlign.Center);

            if (_game.Screen == InefableScreen.Menu)
            {
                DrawMenuOverlay(ui, "INEFABLE", "Clear five waves in the dungeon", _game.MainMenu, 470f);
            }
            else if (_game.Screen == InefableScreen.Paused)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == InefableScreen.GameOver)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
            else if (_game.Screen == InefableScreen.Victory)
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 155));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "DUNGEON CLEARED");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the menu overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        /// <param name="menu">The menu</param>
        /// <param name="menuTop">The menu top</param>
        private void DrawMenuOverlay(UiBatch ui, string title, string subtitle, UiMenu menu, float menuTop)
        {
            if (_menuBackground != null)
            {
                ui.BackgroundImage(_menuBackground, 0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(110, 110, 130, 255));
            }
            else
            {
                ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(8, 10, 20, 230));
            }

            ui.Rect(0f, 0f, InefableGame.DesignWidth, InefableGame.DesignHeight, new Color(0, 0, 0, 120));
            if (_icon != null)
            {
                ui.Image(_icon, 576f, 40f, 128f, 128f);
            }

            ui.Text(title, 640f, 168f, new Color(255, 222, 146, 255), 4f, UiTextAlign.Center);
            ui.Text(subtitle, 640f, 386f, new Color(220, 226, 240, 255), 1.4f, UiTextAlign.Center);
            menu.Draw(ui, 640f, menuTop, "MAIN MENU");
        }

        /// <summary>
        /// Draws the arena using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawArena(UiBatch ui)
        {
            float width = InefableGame.ArenaRight - InefableGame.ArenaLeft;
            float height = InefableGame.ArenaBottom - InefableGame.ArenaTop;
            ui.Rect(InefableGame.ArenaLeft, InefableGame.ArenaTop, width, height, new Color(24, 28, 38, 255));
            if (_floor != null)
            {
                for (float y = InefableGame.ArenaTop; y < InefableGame.ArenaBottom; y += 56f)
                {
                    for (float x = InefableGame.ArenaLeft; x < InefableGame.ArenaRight; x += 56f)
                    {
                        float drawWidth = Math.Min(56f, InefableGame.ArenaRight - x);
                        float drawHeight = Math.Min(56f, InefableGame.ArenaBottom - y);
                        ui.Image(_floor, x, y, drawWidth, drawHeight, new Color(130, 140, 160, 255));
                    }
                }
            }

            if (_wallLeft != null)
            {
                for (float y = 0f; y < InefableGame.DesignHeight; y += 48f)
                {
                    ui.Image(_wallLeft, 22f, y, 48f, 48f);
                }
            }

            if (_wallRight != null)
            {
                for (float y = 0f; y < InefableGame.DesignHeight; y += 48f)
                {
                    ui.Image(_wallRight, 1210f, y, 48f, 48f);
                }
            }

            ui.Outline(InefableGame.ArenaLeft, InefableGame.ArenaTop, width, height, 3f, new Color(110, 142, 190, 255));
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

            float size = 86f;
            float x = _game.PlayerX - size * 0.5f;
            float y = _game.PlayerY - size * 0.5f;
            if (_player != null)
            {
                ui.ImageRegion(_player, x, y, size, size, 0f, 0f, 32f, 48f);
            }
            else
            {
                ui.Rect(x + 16f, y + 12f, 54f, 64f, new Color(120, 220, 255, 255));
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
                InefableEnemy enemy = _game.Enemies[i];
                Image frame = _enemyFrames.Length > 0 ? _enemyFrames[enemy.Kind % _enemyFrames.Length] : null;
                float size = 68f;
                float x = enemy.X - size * 0.5f;
                float y = enemy.Y - size * 0.5f;
                if (frame != null)
                {
                    ui.Image(frame, x, y, size, size);
                }
                else
                {
                    ui.Rect(x, y, size, size, new Color(200, 90, 110, 255));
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
                InefableShot shot = _game.Shots[i];
                if (_projectile != null)
                {
                    ui.Image(_projectile, shot.X - 12f, shot.Y - 12f, 24f, 24f);
                }
                else
                {
                    ui.Rect(shot.X - 6f, shot.Y - 6f, 12f, 12f, new Color(255, 230, 150, 255));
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
                InefablePickup pickup = _game.Pickups[i];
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
