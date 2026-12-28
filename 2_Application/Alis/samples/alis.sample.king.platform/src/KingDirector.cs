// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KingDirector.cs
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

namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the King Platform sample.
    /// </summary>
    public sealed class KingDirector : ImmediateModeGame
    {
        /// <summary>
        /// The player draw size
        /// </summary>
        private const float PlayerDrawSize = 56f;
        /// <summary>
        /// The king game
        /// </summary>
        private readonly KingGame _game = new KingGame();
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _backgrounds = new Image[3];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _platformTiles = new Image[3];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _coinFrames = new Image[6];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _batFrames = new Image[4];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _spikerFrames = new Image[4];
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The tile
        /// </summary>
        private Image _tile;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The player sprite
        /// </summary>
        private Image _playerSprite;
        /// <summary>
        /// The player frames
        /// </summary>
        private Image[] _playerFrames;
        /// <summary>
        /// The enemy frames
        /// </summary>
        private Image[] _enemyFrames;
        /// <summary>
        /// The goal flag
        /// </summary>
        private Image _goalFlag;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
        /// <summary>
        /// The jump queued
        /// </summary>
        private bool _jumpQueued;
        /// <summary>
        /// The animation time
        /// </summary>
        private float _animationTime;

        /// <summary>Gets the pure game simulation.</summary>
        public KingGame Game => _game;

        /// <summary>Loads platformer assets and starts music.</summary>
        protected override void OnGameStart()
        {
            _tile = TryLoadImage("tile_01.bmp");
            _icon = TryLoadImage("app.bmp");
            _playerSprite = TryLoadImage("tile023.bmp");
            _playerFrames = new[]
            {
                TryLoadImage("tile036.bmp"), TryLoadImage("tile038.bmp"), TryLoadImage("tile039.bmp")
            };
            _enemyFrames = new[]
            {
                TryLoadImage("tile069.bmp"), TryLoadImage("tile070.bmp"), TryLoadImage("tile071.bmp"), TryLoadImage("tile072.bmp")
            };
            for (int i = 0; i < _backgrounds.Length; i++)
            {
                _backgrounds[i] = TryLoadImage("bg_king_" + i + ".bmp");
            }

            string[] tileNames = { "tile_grass.bmp", "tile_ruins.bmp", "tile_castle.bmp" };
            for (int i = 0; i < _platformTiles.Length; i++)
            {
                _platformTiles[i] = TryLoadImage(tileNames[i]);
            }

            for (int i = 0; i < _coinFrames.Length; i++)
            {
                _coinFrames[i] = TryLoadImage("coin_" + i + ".bmp");
            }

            for (int i = 0; i < _batFrames.Length; i++)
            {
                _batFrames[i] = TryLoadImage("bat_" + i + ".bmp");
            }

            for (int i = 0; i < _spikerFrames.Length; i++)
            {
                _spikerFrames[i] = TryLoadImage("spiker_" + i + ".bmp");
            }

            _goalFlag = TryLoadImage("goal_flag.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 50f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the platformer simulation and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            HandlePointer();
            int beforeLives = _game.Lives;
            int beforeScore = _game.Score;
            int beforeCoins = _game.CoinsCollected;
            _game.Update(deltaTime, _left, _right, _jumpQueued);
            _jumpQueued = false;
            if (_game.Lives < beforeLives)
            {
                PlaySound("soundtrack.wav", 40f);
            }
            else if (_game.Score > beforeScore && (_game.CoinsCollected > beforeCoins || _game.Screen == KingScreen.Playing))
            {
                PlaySound("soundtrack.wav", 35f);
            }
        }

        /// <summary>Handles keys for menus, movement and fullscreen.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11 || key == ConsoleKey.F)
            {
                ToggleFullscreen();
                return;
            }

            UpdateMovement(key, true);
            if (key == ConsoleKey.Spacebar || key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _jumpQueued = true;
            }

            switch (_game.Screen)
            {
                case KingScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case KingScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case KingScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case KingScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case KingScreen.LevelComplete:
                    NavigateOrActivate(key, _game.LevelCompleteMenu, ActivateLevelCompleteMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case KingScreen.Victory:
                    NavigateOrActivate(key, _game.VictoryMenu, ActivateVictoryMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Keeps held movement flags synchronized.</summary>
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

        /// <summary>
        /// Toggles the fullscreen
        /// </summary>
        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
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
            if (item == "Play")
            {
                StartRun();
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
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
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
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the level complete menu
        /// </summary>
        private void ActivateLevelCompleteMenu()
        {
            string item = _game.LevelCompleteMenu.SelectedItem;
            if (item == "Next Level")
            {
                _game.NextLevel();
                _jumpQueued = false;
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the victory menu
        /// </summary>
        private void ActivateVictoryMenu()
        {
            string item = _game.VictoryMenu.SelectedItem;
            if (item == "Play Again")
            {
                StartRun();
            }
            else if (item == "Main Menu")
            {
                ReturnToMenu();
            }
        }

        /// <summary>
        /// Starts the run
        /// </summary>
        private void StartRun()
        {
            _game.StartGame();
            _jumpQueued = false;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            _jumpQueued = false;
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
            if (_game.Screen == KingScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == KingScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == KingScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == KingScreen.LevelComplete)
            {
                TryPointer(_game.LevelCompleteMenu, point, 420f, ActivateLevelCompleteMenu);
            }
            else if (_game.Screen == KingScreen.Victory)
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

        /// <summary>Draws the platformer world and overlay menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            int theme = (int) _game.Theme;
            Image background = _backgrounds[Math.Max(0, Math.Min(_backgrounds.Length - 1, theme))];
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight);
            }
            else
            {
                DrawFallbackBackground(ui, _game.Theme);
            }

            float cameraX = _game.CameraX;
            DrawPlatforms(ui, cameraX);
            DrawCoins(ui, cameraX);
            DrawGoal(ui, cameraX);
            DrawEnemies(ui, cameraX);
            DrawPlayer(ui, cameraX);
            DrawHud(ui);

            if (_game.Screen == KingScreen.Menu)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(12, 24, 42, 190));
                if (_icon != null)
                {
                    ui.Image(_icon, 576f, 70f, 128f, 128f);
                }

                ui.Text("KING PLATFORM", 640f, 34f, new Color(255, 224, 128, 255), 4f, UiTextAlign.Center);
                ui.Text("Three levels  •  collect every coin  •  stomp enemies and reach the royal banner",
                    640f, 300f, new Color(210, 228, 246, 255), 1.25f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == KingScreen.Paused)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == KingScreen.GameOver)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(0, 0, 0, 170));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
            else if (_game.Screen == KingScreen.LevelComplete)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(8, 20, 34, 165));
                ui.Text("LEVEL " + _game.LevelNumber + " CLEARED!", 640f, 120f, new Color(255, 226, 138, 255), 2.8f,
                    UiTextAlign.Center);
                ui.Text(_game.LevelName + "  •  Coins " + _game.CoinsCollected + "/" + _game.TotalCoins + "  •  Score " +
                        _game.Score, 640f, 200f, new Color(214, 232, 246, 255), 1.25f, UiTextAlign.Center);
                _game.LevelCompleteMenu.Draw(ui, 640f, 420f, "NEXT STOP");
            }
            else if (_game.Screen == KingScreen.Victory)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(4, 20, 14, 165));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "ROYAL VICTORY");
                ui.Text("All " + KingGame.LevelCount + " levels cleared!  Score: " + _game.Score + "   Best: " + _game.BestScore,
                    640f, 570f, new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the fallback background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="theme">The theme</param>
        private static void DrawFallbackBackground(UiBatch ui, KingTheme theme)
        {
            if (theme == KingTheme.SunsetRuins)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(214, 130, 102, 255));
                ui.Rect(0f, 470f, KingGame.ViewWidth, 250f, new Color(111, 70, 84, 255));
            }
            else if (theme == KingTheme.NightCastle)
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(19, 24, 62, 255));
                ui.Rect(0f, 470f, KingGame.ViewWidth, 250f, new Color(30, 34, 73, 255));
            }
            else
            {
                ui.Rect(0f, 0f, KingGame.ViewWidth, KingGame.ViewHeight, new Color(72, 164, 210, 255));
                ui.Rect(0f, 470f, KingGame.ViewWidth, 250f, new Color(64, 142, 112, 255));
                ui.Rect(0f, 540f, KingGame.ViewWidth, 180f, new Color(52, 122, 96, 255));
            }
        }

        /// <summary>
        /// Draws the platforms using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cameraX">The camera</param>
        private void DrawPlatforms(UiBatch ui, float cameraX)
        {
            int theme = Math.Max(0, Math.Min(_platformTiles.Length - 1, (int) _game.Theme));
            Image tile = _platformTiles[theme] ?? _tile;
            for (int i = 0; i < _game.Platforms.Count; i++)
            {
                KingPlat platform = _game.Platforms[i];
                float screenX = platform.X - cameraX;
                if (screenX + platform.Width < 0f || screenX > KingGame.ViewWidth)
                {
                    continue;
                }

                if (tile != null)
                {
                    float sourceWidth = tile.Width;
                    float sourceHeight = tile.Height;
                    for (float x = 0f; x < platform.Width; x += 48f)
                    {
                        float width = Math.Min(48f, platform.Width - x);
                        for (float y = 0f; y < Math.Min(platform.Height, 96f); y += 48f)
                        {
                            float height = Math.Min(48f, platform.Height - y);
                            ui.ImageRegion(tile, screenX + x, platform.Y + y, width, height,
                                0f, 0f, sourceWidth, sourceHeight);
                        }
                    }
                }
                else
                {
                    Color body = _game.Theme == KingTheme.NightCastle
                        ? new Color(75, 81, 108, 255)
                        : _game.Theme == KingTheme.SunsetRuins ? new Color(164, 132, 104, 255) : new Color(108, 82, 58, 255);
                    ui.Rect(screenX, platform.Y, platform.Width, platform.Height, body);
                }

                if (platform.Motion != KingPlatformMotion.Static)
                {
                    ui.Outline(screenX - 2f, platform.Y - 2f, platform.Width + 4f, platform.Height + 4f, 2f,
                        new Color(255, 222, 126, 190));
                }
                else
                {
                    Color rim = _game.Theme == KingTheme.NightCastle
                        ? new Color(155, 171, 211, 255)
                        : _game.Theme == KingTheme.SunsetRuins ? new Color(235, 195, 138, 255) : new Color(116, 188, 96, 255);
                    ui.Rect(screenX, platform.Y, platform.Width, 6f, rim);
                }
            }
        }

        /// <summary>
        /// Draws the coins using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cameraX">The camera</param>
        private void DrawCoins(UiBatch ui, float cameraX)
        {
            for (int i = 0; i < _game.Coins.Count; i++)
            {
                KingCoin coin = _game.Coins[i];
                if (coin.Collected)
                {
                    continue;
                }

                float x = coin.X - cameraX;
                if (x < -40f || x > KingGame.ViewWidth + 40f)
                {
                    continue;
                }

                Image frame = _coinFrames.Length > 0
                    ? _coinFrames[((int) (_animationTime * 10f) + i) % _coinFrames.Length]
                    : null;
                if (frame != null)
                {
                    ui.Image(frame, x - 15f, coin.Y - 20f, 30f, 40f);
                }
                else
                {
                    ui.Rect(x - 12f, coin.Y - 18f, 24f, 36f, new Color(255, 208, 74, 255));
                    ui.Rect(x - 6f, coin.Y - 8f, 12f, 16f, new Color(255, 240, 164, 255));
                }
            }
        }

        /// <summary>
        /// Draws the goal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cameraX">The camera</param>
        private void DrawGoal(UiBatch ui, float cameraX)
        {
            float x = _game.GoalX - cameraX;
            if (x < -140f || x > KingGame.ViewWidth + 140f)
            {
                return;
            }

            if (_goalFlag != null)
            {
                ui.Image(_goalFlag, x - 20f, 376f, 112f, 244f);
            }
            else
            {
                ui.Line(x, 620f, x, 380f, 5f, new Color(246, 240, 220, 255));
                ui.Rect(x, 380f, 74f, 44f, new Color(190, 52, 64, 255));
                ui.Rect(x + 24f, 390f, 26f, 24f, new Color(255, 220, 120, 255));
            }
        }

        /// <summary>
        /// Draws the enemies using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cameraX">The camera</param>
        private void DrawEnemies(UiBatch ui, float cameraX)
        {
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                KingEnemy enemy = _game.Enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                float screenX = enemy.X - cameraX;
                if (screenX < -80f || screenX > KingGame.ViewWidth + 80f)
                {
                    continue;
                }

                Image frame;
                if (enemy.Kind == KingEnemyKind.Flyer)
                {
                    frame = _batFrames.Length > 0 ? _batFrames[((int) (_animationTime * 9f) + i) % _batFrames.Length] : null;
                }
                else if (enemy.Kind == KingEnemyKind.Spiker)
                {
                    frame = _spikerFrames.Length > 0 ? _spikerFrames[((int) (_animationTime * 8f) + i) % _spikerFrames.Length] : null;
                }
                else
                {
                    frame = _enemyFrames.Length > 0 ? _enemyFrames[((int) (_animationTime * 6f) + i) % _enemyFrames.Length] : null;
                }

                if (frame != null)
                {
                    ui.Image(frame, screenX, enemy.Y, KingGame.EnemySize, KingGame.EnemySize);
                }
                else
                {
                    Color fallback = enemy.Kind == KingEnemyKind.Flyer
                        ? new Color(94, 70, 138, 255)
                        : enemy.Kind == KingEnemyKind.Spiker ? new Color(190, 70, 68, 255) : new Color(66, 154, 80, 255);
                    ui.Rect(screenX, enemy.Y, KingGame.EnemySize, KingGame.EnemySize, fallback);
                }
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cameraX">The camera</param>
        private void DrawPlayer(UiBatch ui, float cameraX)
        {
            float screenX = _game.PlayerX - cameraX;
            float screenY = _game.PlayerY;
            Image frame = _playerSprite;
            if (_playerFrames != null && (_left || _right || !_game.IsGrounded))
            {
                frame = _playerFrames[((int) (_animationTime * 10f) % _playerFrames.Length)] ?? _playerSprite;
            }

            float drawX = screenX - (PlayerDrawSize - KingGame.PlayerWidth) * 0.5f;
            float drawY = screenY + KingGame.PlayerHeight - PlayerDrawSize;
            if (frame != null)
            {
                ui.Image(frame, drawX, drawY, PlayerDrawSize, PlayerDrawSize);
            }
            else
            {
                ui.Rect(screenX, screenY, KingGame.PlayerWidth, KingGame.PlayerHeight, new Color(245, 196, 90, 255));
                ui.Rect(screenX + 10f, screenY + 8f, 10f, 20f, new Color(255, 232, 180, 255));
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            ui.Text("SCORE " + _game.Score, 24f, 20f, new Color(255, 248, 220, 255), 1.35f);
            Image coin = _coinFrames.Length > 0 ? _coinFrames[0] : null;
            if (coin != null)
            {
                ui.Image(coin, 196f, 12f, 24f, 32f);
            }

            ui.Text("COINS " + _game.CoinsCollected + "/" + _game.TotalCoins, 226f, 20f,
                new Color(255, 231, 132, 255), 1.3f);
            ui.Text("LEVEL " + _game.LevelNumber + "/" + KingGame.LevelCount + "  •  " + _game.LevelName,
                640f, 20f, new Color(255, 248, 220, 255), 1.3f, UiTextAlign.Center);
            ui.Text("LIVES " + _game.Lives, 1256f, 20f, new Color(255, 190, 160, 255), 1.35f, UiTextAlign.Right);
            ui.Text("A / D or LEFT / RIGHT MOVE  •  SPACE / UP JUMP  •  STOMP ENEMIES  •  F11 FULLSCREEN  •  ESC PAUSE",
                640f, 686f, new Color(225, 240, 250, 255), 1.0f, UiTextAlign.Center);
        }
    }
}
