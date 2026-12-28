// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RogueDirector.cs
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

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Rogue dungeon sample.
    /// </summary>
    public sealed class RogueDirector : ImmediateModeGame
    {
        /// <summary>
        /// The rogue game
        /// </summary>
        private readonly RogueGame _game = new RogueGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The wall
        /// </summary>
        private Image _wall;
        /// <summary>
        /// The exit
        /// </summary>
        private Image _exit;
        /// <summary>
        /// The treasure
        /// </summary>
        private Image _treasure;
        /// <summary>
        /// The decor
        /// </summary>
        private Image _decor;
        /// <summary>
        /// The player frames
        /// </summary>
        private Image[] _playerFrames;
        /// <summary>
        /// The enemy frames
        /// </summary>
        private Image[] _enemyFrames;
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
        public RogueGame Game => _game;

        /// <summary>Loads dungeon assets and starts music.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("app.bmp");
            _wall = TryLoadImage("tree-001.bmp");
            _exit = TryLoadImage("well-001.bmp");
            _treasure = TryLoadImage("flower-005.bmp");
            _decor = TryLoadImage("train-001.bmp");
            _playerFrames = new[]
            {
                TryLoadImage("tile000.bmp"), TryLoadImage("tile001.bmp"),
                TryLoadImage("tile002.bmp"), TryLoadImage("tile003.bmp")
            };
            _enemyFrames = new[]
            {
                TryLoadImage("tile017.bmp"), TryLoadImage("tile018.bmp"),
                TryLoadImage("tile019.bmp"), TryLoadImage("tile020.bmp")
            };
            _music = CreateAudioSource("soundtrack.wav", true, 48f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the dungeon simulation and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            HandlePointer();
            float moveX = (_right ? 1f : 0f) - (_left ? 1f : 0f);
            float moveY = (_down ? 1f : 0f) - (_up ? 1f : 0f);
            _game.Update(deltaTime, moveX, moveY);
        }

        /// <summary>Handles keys for menus, movement and attacks.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case RogueScreen.Menu:
                    NavigateOrActivate(key, _game.MainMenu, ActivateMainMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case RogueScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar || key == ConsoleKey.E)
                    {
                        _game.Attack();
                    }

                    break;
                case RogueScreen.Paused:
                    NavigateOrActivate(key, _game.PauseMenu, ActivatePauseMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case RogueScreen.GameOver:
                    NavigateOrActivate(key, _game.GameOverMenu, ActivateGameOverMenu);
                    if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
                case RogueScreen.Victory:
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
            if (item == "Enter Dungeon")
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
            if (item == "Descend Again")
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
            if (_game.Screen == RogueScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == RogueScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == RogueScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
            }
            else if (_game.Screen == RogueScreen.Victory)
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

        /// <summary>Draws the dungeon floor, actors, HUD and menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(10, 12, 18, 255));
            float boardWidth = RogueGame.GridWidth * RogueGame.TileSize;
            float boardHeight = RogueGame.GridHeight * RogueGame.TileSize;
            ui.Rect(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, new Color(22, 28, 36, 255));
            for (int y = 0; y < RogueGame.GridHeight; y++)
            {
                for (int x = 0; x < RogueGame.GridWidth; x++)
                {
                    float px = RogueGame.BoardX + x * RogueGame.TileSize;
                    float py = RogueGame.BoardY + y * RogueGame.TileSize;
                    if (_game.IsWall(x, y) && x > 0 && y > 0 && x < RogueGame.GridWidth - 1 && y < RogueGame.GridHeight - 1)
                    {
                        if (_wall != null)
                        {
                            ui.Image(_wall, px, py, RogueGame.TileSize, RogueGame.TileSize);
                        }
                        else
                        {
                            ui.Rect(px + 2f, py + 2f, RogueGame.TileSize - 4f, RogueGame.TileSize - 4f, new Color(52, 84, 62, 255));
                        }
                    }
                    else
                    {
                        Color floor = ((x + y) % 2 == 0) ? new Color(26, 33, 44, 255) : new Color(30, 38, 50, 255);
                        ui.Rect(px, py, RogueGame.TileSize, RogueGame.TileSize, floor);
                    }
                }
            }

            ui.Outline(RogueGame.BoardX, RogueGame.BoardY, boardWidth, boardHeight, 3f, new Color(116, 148, 192, 255));
            DrawExit(ui);
            DrawTreasures(ui);
            DrawEnemies(ui);
            DrawPlayer(ui);
            ui.Text("FLOOR " + _game.Level + "/" + RogueGame.FinalLevel, 24f, 20f, new Color(240, 244, 255, 255), 1.35f);
            ui.Text("TREASURE " + _game.CollectedTreasures + "/" + _game.TotalTreasures, 640f, 20f,
                new Color(255, 226, 140, 255), 1.35f, UiTextAlign.Center);
            ui.Text("HEALTH " + _game.Health, 1256f, 20f, new Color(255, 156, 156, 255), 1.35f, UiTextAlign.Right);
            ui.Text("WASD / ARROWS MOVE  •  SPACE ATTACK  •  ESC PAUSE", 640f, 680f,
                new Color(145, 170, 200, 255), 1.1f, UiTextAlign.Center);

            if (_game.Screen == RogueScreen.Menu)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(4, 6, 12, 200));
                if (_icon != null)
                {
                    ui.Image(_icon, 560f, 62f, 160f, 160f);
                }

                ui.Text("ROGUE", 640f, 28f, new Color(255, 222, 136, 255), 4f, UiTextAlign.Center);
                ui.Text("Collect every treasure, open the well and descend three floors", 640f, 300f,
                    new Color(200, 218, 236, 255), 1.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == RogueScreen.Paused)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == RogueScreen.GameOver)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 175));
                _game.GameOverMenu.Draw(ui, 640f, 360f, "YOU FELL");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
            else if (_game.Screen == RogueScreen.Victory)
            {
                ui.Rect(0f, 0f, RogueGame.DesignWidth, RogueGame.DesignHeight, new Color(0, 0, 0, 155));
                _game.VictoryMenu.Draw(ui, 640f, 360f, "DUNGEON CLEARED");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(255, 232, 170, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the exit using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawExit(UiBatch ui)
        {
            float x = _game.ExitX - RogueGame.TileSize * 0.5f;
            float y = _game.ExitY - RogueGame.TileSize * 0.5f;
            Color tint = _game.ExitOpen ? new Color(255, 240, 180, 255) : new Color(150, 150, 160, 180);
            if (_exit != null)
            {
                ui.Image(_exit, x, y, RogueGame.TileSize, RogueGame.TileSize, tint);
            }
            else
            {
                ui.Rect(x + 4f, y + 4f, RogueGame.TileSize - 8f, RogueGame.TileSize - 8f, new Color(110, 180, 240, 255));
            }

            if (_game.ExitOpen)
            {
                ui.Outline(x - 4f, y - 4f, RogueGame.TileSize + 8f, RogueGame.TileSize + 8f, 2f, new Color(255, 230, 130, 255));
            }
        }

        /// <summary>
        /// Draws the treasures using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTreasures(UiBatch ui)
        {
            for (int i = 0; i < _game.Treasures.Count; i++)
            {
                RogueTreasure treasure = _game.Treasures[i];
                if (treasure.Collected)
                {
                    continue;
                }

                float x = treasure.X - 18f;
                float y = treasure.Y - 18f;
                if (_treasure != null)
                {
                    ui.Image(_treasure, x, y, 36f, 36f);
                }
                else
                {
                    ui.Rect(x + 6f, y + 6f, 24f, 24f, new Color(255, 214, 90, 255));
                }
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
                RogueEnemy enemy = _game.Enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                Image frame = _enemyFrames.Length > 0 ? _enemyFrames[enemy.Kind % _enemyFrames.Length] : null;
                float x = enemy.X - 18f;
                float y = enemy.Y - 30f;
                if (frame != null)
                {
                    ui.Image(frame, x, y, 36f, 58f);
                }
                else
                {
                    ui.Rect(x + 4f, y + 12f, 28f, 42f, new Color(200, 90, 110, 255));
                }
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayer(UiBatch ui)
        {
            int frameIndex = (int) (_animationTime * 8f) % 4;
            Image frame = _playerFrames.Length > 0 ? _playerFrames[frameIndex] : null;
            float x = _game.PlayerX - 18f;
            float y = _game.PlayerY - 30f;
            if (frame != null)
            {
                ui.Image(frame, x, y, 36f, 58f);
            }
            else
            {
                ui.Rect(x + 5f, y + 12f, 26f, 44f, new Color(120, 220, 255, 255));
            }

            if (_game.AttackSwing > 0f)
            {
                ui.Line(_game.PlayerX, _game.PlayerY, _game.PlayerX + _game.FacingX * 46f,
                    _game.PlayerY + _game.FacingY * 46f, 4f, new Color(255, 244, 170, 255));
            }
        }
    }
}
