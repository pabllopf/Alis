// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SplitCameraDirector.cs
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

namespace Alis.Sample.SplitCamera
{
    /// <summary>
    ///     Immediate-mode presentation and input director for the Split Camera duel sample.
    /// </summary>
    public sealed class SplitCameraDirector : ImmediateModeGame
    {
        /// <summary>
        /// The split camera game
        /// </summary>
        private readonly SplitCameraGame _game = new SplitCameraGame();
        /// <summary>
        /// The decor
        /// </summary>
        private readonly float[] _decorX = { 240f, 620f, 980f, 1380f, 1640f, 420f, 1180f };
        /// <summary>
        /// The decor
        /// </summary>
        private readonly float[] _decorY = { 220f, 760f, 180f, 760f, 260f, 640f, 560f };
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The tree
        /// </summary>
        private Image _tree;
        /// <summary>
        /// The star
        /// </summary>
        private Image _star;
        /// <summary>
        /// The frames
        /// </summary>
        private Image[] _p1Frames;
        /// <summary>
        /// The frames
        /// </summary>
        private Image[] _p2Frames;
        /// <summary>
        /// The up
        /// </summary>
        private bool _p1Up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _p1Down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _p1Left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _p1Right;
        /// <summary>
        /// The up
        /// </summary>
        private bool _p2Up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _p2Down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _p2Left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _p2Right;
        /// <summary>
        /// The animation time
        /// </summary>
        private float _animationTime;

        /// <summary>Gets the pure game simulation.</summary>
        public SplitCameraGame Game => _game;

        /// <summary>Loads split-camera assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _icon = TryLoadImage("icon/app.bmp");
            _tree = TryLoadImage("tree-001.bmp");
            _star = TryLoadImage("flower-005.bmp");
            _p1Frames = new[]
            {
                TryLoadImage("tile000.bmp"), TryLoadImage("tile001.bmp"),
                TryLoadImage("tile002.bmp"), TryLoadImage("tile003.bmp")
            };
            _p2Frames = new[]
            {
                TryLoadImage("tile034.bmp"), TryLoadImage("tile035.bmp"),
                TryLoadImage("tile036.bmp"), TryLoadImage("tile037.bmp")
            };
            _music = CreateAudioSource("audio/soundtrack.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the duel and pointer menus.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            HandlePointer();
            float p1X = (_p1Right ? 1f : 0f) - (_p1Left ? 1f : 0f);
            float p1Y = (_p1Down ? 1f : 0f) - (_p1Up ? 1f : 0f);
            float p2X = (_p2Right ? 1f : 0f) - (_p2Left ? 1f : 0f);
            float p2Y = (_p2Down ? 1f : 0f) - (_p2Up ? 1f : 0f);
            _game.Update(deltaTime, p1X, p1Y, p2X, p2Y);
        }

        /// <summary>Handles keys for menus, movement and dashes.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            UpdateMovement(key, true);
            switch (_game.Screen)
            {
                case SplitCameraScreen.Menu:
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

                    break;
                case SplitCameraScreen.Playing:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        _game.TryDash(0);
                    }
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.OemPlus)
                    {
                        _game.TryDash(1);
                    }

                    break;
                case SplitCameraScreen.Paused:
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

                    break;
                case SplitCameraScreen.GameOver:
                    if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.GameOverMenu.MoveSelection(-1);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.GameOverMenu.MoveSelection(1);
                    }
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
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
            if (key == ConsoleKey.W)
            {
                _p1Up = down;
            }
            else if (key == ConsoleKey.S)
            {
                _p1Down = down;
            }
            else if (key == ConsoleKey.A)
            {
                _p1Left = down;
            }
            else if (key == ConsoleKey.D)
            {
                _p1Right = down;
            }
            else if (key == ConsoleKey.UpArrow)
            {
                _p2Up = down;
            }
            else if (key == ConsoleKey.DownArrow)
            {
                _p2Down = down;
            }
            else if (key == ConsoleKey.LeftArrow)
            {
                _p2Left = down;
            }
            else if (key == ConsoleKey.RightArrow)
            {
                _p2Right = down;
            }
        }

        /// <summary>
        /// Activates the main menu
        /// </summary>
        private void ActivateMainMenu()
        {
            string item = _game.MainMenu.SelectedItem;
            if (item == "Start Duel")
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
            if (item == "Rematch")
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
            if (_game.Screen == SplitCameraScreen.Menu)
            {
                TryPointer(_game.MainMenu, point, 470f, ActivateMainMenu);
            }
            else if (_game.Screen == SplitCameraScreen.Paused)
            {
                TryPointer(_game.PauseMenu, point, 320f, ActivatePauseMenu);
            }
            else if (_game.Screen == SplitCameraScreen.GameOver)
            {
                TryPointer(_game.GameOverMenu, point, 360f, ActivateGameOverMenu);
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

        /// <summary>Draws both camera views, HUD and overlay menus.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            ui.Rect(0f, 0f, SplitCameraGame.DesignWidth, SplitCameraGame.DesignHeight, new Color(6, 8, 12, 255));
            DrawView(ui, 0f, _game.PlayerOne.CameraX, _game.PlayerOne.CameraY, _p1Frames, new Color(96, 190, 255, 255), "P1");
            DrawView(ui, 640f, _game.PlayerTwo.CameraX, _game.PlayerTwo.CameraY, _p2Frames, new Color(255, 150, 110, 255), "P2");
            ui.Rect(638f, 0f, 4f, 720f, new Color(230, 236, 246, 255));

            if (_game.Screen == SplitCameraScreen.Menu)
            {
                ui.Rect(0f, 0f, SplitCameraGame.DesignWidth, SplitCameraGame.DesignHeight, new Color(4, 8, 14, 190));
                if (_icon != null)
                {
                    ui.Image(_icon, 576f, 58f, 128f, 128f);
                }

                ui.Text("SPLIT CAMERA", 640f, 26f, new Color(255, 222, 144, 255), 3.8f, UiTextAlign.Center);
                ui.Text("P1: WASD + SPACE DASH   •   P2: ARROWS + ENTER DASH", 640f, 300f,
                    new Color(206, 222, 242, 255), 1.2f, UiTextAlign.Center);
                ui.Text("First player to collect " + SplitCameraGame.TargetScore + " stars wins", 640f, 334f,
                    new Color(206, 222, 242, 255), 1.2f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
            }
            else if (_game.Screen == SplitCameraScreen.Paused)
            {
                ui.Rect(0f, 0f, SplitCameraGame.DesignWidth, SplitCameraGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == SplitCameraScreen.GameOver)
            {
                ui.Rect(0f, 0f, SplitCameraGame.DesignWidth, SplitCameraGame.DesignHeight, new Color(0, 0, 0, 160));
                _game.GameOverMenu.Draw(ui, 640f, 360f, _game.WinnerText);
            }
        }

        /// <summary>
        /// Draws the view using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="frames">The frames</param>
        /// <param name="accent">The accent</param>
        /// <param name="label">The label</param>
        private void DrawView(UiBatch ui, float offsetX, float cameraX, float cameraY,
            Image[] frames, Color accent, string label)
        {
            ui.Rect(offsetX, 0f, 640f, 720f, new Color(20, 28, 22, 255));
            float startX = -(cameraX % 64f);
            float startY = -(cameraY % 64f);
            for (float y = startY; y < 720f; y += 64f)
            {
                for (float x = startX; x < 640f; x += 64f)
                {
                    float worldX = cameraX + x;
                    float worldY = cameraY + y;
                    Color floor = (((int) (worldX / 64f) + (int) (worldY / 64f)) % 2 == 0)
                        ? new Color(28, 40, 30, 255)
                        : new Color(24, 34, 26, 255);
                    ui.Rect(offsetX + x, y, 64f, 64f, floor);
                }
            }

            for (int i = 0; i < _decorX.Length; i++)
            {
                float screenX = _decorX[i] - cameraX;
                float screenY = _decorY[i] - cameraY;
                if (screenX < -64f || screenX > 640f || screenY < -64f || screenY > 720f)
                {
                    continue;
                }

                if (_tree != null)
                {
                    ui.Image(_tree, offsetX + screenX - 32f, screenY - 32f, 64f, 64f);
                }
                else
                {
                    ui.Rect(offsetX + screenX - 16f, screenY - 16f, 32f, 32f, new Color(42, 92, 58, 255));
                }
            }

            for (int i = 0; i < _game.Stars.Count; i++)
            {
                SplitStar star = _game.Stars[i];
                float screenX = star.X - cameraX;
                float screenY = star.Y - cameraY;
                if (screenX < -30f || screenX > 670f || screenY < -30f || screenY > 750f)
                {
                    continue;
                }

                if (_star != null)
                {
                    ui.Image(_star, offsetX + screenX - 22f, screenY - 22f, 44f, 44f);
                }
                else
                {
                    ui.Rect(offsetX + screenX - 12f, screenY - 12f, 24f, 24f, new Color(255, 224, 110, 255));
                }
            }

            DrawActor(ui, offsetX, cameraX, cameraY, _game.PlayerTwo, _p2Frames, new Color(255, 150, 110, 255));
            DrawActor(ui, offsetX, cameraX, cameraY, _game.PlayerOne, _p1Frames, new Color(96, 190, 255, 255));
            ui.Outline(offsetX + 2f, 2f, 636f, 716f, 2f, accent);
            ui.Text(label, offsetX + 18f, 18f, accent, 1.4f);
            ui.Text(label == "P1" ? _game.PlayerOne.Score.ToString() : _game.PlayerTwo.Score.ToString(),
                offsetX + 310f, 18f, new Color(255, 248, 220, 255), 1.8f, UiTextAlign.Center);
            ui.Text("ESC PAUSE", offsetX + 622f, 18f, new Color(180, 198, 214, 220), 1.1f, UiTextAlign.Right);
        }

        /// <summary>
        /// Draws the actor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="offsetX">The offset</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="player">The player</param>
        /// <param name="frames">The frames</param>
        /// <param name="fallback">The fallback</param>
        private void DrawActor(UiBatch ui, float offsetX, float cameraX, float cameraY,
            SplitPlayer player, Image[] frames, Color fallback)
        {
            float screenX = player.X - cameraX;
            float screenY = player.Y - cameraY;
            if (screenX < -40f || screenX > 680f || screenY < -60f || screenY > 780f)
            {
                return;
            }

            int frameIndex = (int) (_animationTime * 8f) % Math.Max(1, frames.Length);
            Image frame = frames.Length > 0 ? frames[frameIndex] : null;
            float size = 58f;
            if (frame != null)
            {
                ui.Image(frame, offsetX + screenX - size * 0.5f, screenY - size * 0.5f, size, size);
            }
            else
            {
                ui.Rect(offsetX + screenX - 24f, screenY - 24f, 48f, 48f, fallback);
            }
        }
    }
}
