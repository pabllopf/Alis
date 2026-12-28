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
using System.Collections.Generic;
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
        /// <summary>
        /// The dino game
        /// </summary>
        private readonly DinoGame _game = new DinoGame();
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _dinoRun = new Image[4];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _dinoDuck = new Image[2];
        /// <summary>
        /// The image
        /// </summary>
        private readonly Image[] _birdFrames = new Image[2];
        /// <summary>
        /// The dust puff
        /// </summary>
        private readonly List<DustPuff> _dust = new List<DustPuff>();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The dino jump
        /// </summary>
        private Image _dinoJump;
        /// <summary>
        /// The dino hit
        /// </summary>
        private Image _dinoHit;
        /// <summary>
        /// The cactus single
        /// </summary>
        private Image _cactusSingle;
        /// <summary>
        /// The cactus double
        /// </summary>
        private Image _cactusDouble;
        /// <summary>
        /// The cactus cluster
        /// </summary>
        private Image _cactusCluster;
        /// <summary>
        /// The cloud large
        /// </summary>
        private Image _cloudLarge;
        /// <summary>
        /// The cloud small
        /// </summary>
        private Image _cloudSmall;
        /// <summary>
        /// The sun
        /// </summary>
        private Image _sun;
        /// <summary>
        /// The ground tile
        /// </summary>
        private Image _groundTile;
        /// <summary>
        /// The desert background
        /// </summary>
        private Image _desertBackground;
        /// <summary>
        /// The dust sprite
        /// </summary>
        private Image _dustSprite;
        /// <summary>
        /// The white overlay
        /// </summary>
        private Image _whiteOverlay;
        /// <summary>
        /// The icon
        /// </summary>
        private Image _icon;
        /// <summary>
        /// The ground scroll
        /// </summary>
        private float _groundScroll;
        /// <summary>
        /// The visual time
        /// </summary>
        private float _visualTime;
        /// <summary>
        /// The dust timer
        /// </summary>
        private float _dustTimer;
        /// <summary>
        /// The was grounded
        /// </summary>
        private bool _wasGrounded = true;
        /// <summary>
        /// The visual random
        /// </summary>
        private uint _visualRandom = 0xD1A0F00Du;

        /// <summary>
        /// The dust puff class
        /// </summary>
        private sealed class DustPuff
        {
            /// <summary>
            /// Gets or sets the value of the x
            /// </summary>
            public float X { get; set; }
            /// <summary>
            /// Gets or sets the value of the y
            /// </summary>
            public float Y { get; set; }
            /// <summary>
            /// Gets or sets the value of the vx
            /// </summary>
            public float Vx { get; set; }
            /// <summary>
            /// Gets or sets the value of the vy
            /// </summary>
            public float Vy { get; set; }
            /// <summary>
            /// Gets or sets the value of the age
            /// </summary>
            public float Age { get; set; }
            /// <summary>
            /// Gets or sets the value of the duration
            /// </summary>
            public float Duration { get; set; }
            /// <summary>
            /// Gets or sets the value of the size
            /// </summary>
            public float Size { get; set; }
        }

        /// <summary>
        /// Adds the alpha using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(int r, int g, int b, byte alpha) => new Color(r, g, b, (int) alpha);

        /// <summary>Gets the pure game simulation.</summary>
        public DinoGame Game => _game;

        /// <summary>Loads the Dino sprites, backdrop and soundtrack.</summary>
        protected override void OnGameStart()
        {
            for (int i = 0; i < _dinoRun.Length; i++)
            {
                _dinoRun[i] = TryLoadImage("dino_run_" + i + ".bmp");
            }

            for (int i = 0; i < _dinoDuck.Length; i++)
            {
                _dinoDuck[i] = TryLoadImage("dino_duck_" + i + ".bmp");
            }

            for (int i = 0; i < _birdFrames.Length; i++)
            {
                _birdFrames[i] = TryLoadImage("bird_" + i + ".bmp");
            }

            _dinoJump = TryLoadImage("dino_jump.bmp");
            _dinoHit = TryLoadImage("dino_hit.bmp");
            _cactusSingle = TryLoadImage("cactus_single.bmp");
            _cactusDouble = TryLoadImage("cactus_double.bmp");
            _cactusCluster = TryLoadImage("cactus_cluster.bmp");
            _cloudLarge = TryLoadImage("cloud_0.bmp");
            _cloudSmall = TryLoadImage("cloud_1.bmp");
            _sun = TryLoadImage("sun.bmp");
            _groundTile = TryLoadImage("ground_tile.bmp");
            _desertBackground = TryLoadImage("bg_desert.bmp");
            _dustSprite = TryLoadImage("fx_dust.bmp");
            _whiteOverlay = TryLoadImage("ui_white.bmp");
            _icon = TryLoadImage("app.bmp");
            _music = CreateAudioSource("soundtrack.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation, animation timing, dust and menu pointer input.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _visualTime += deltaTime;
            float scrollSpeed = _game.Screen == DinoScreen.Playing ? _game.Speed : 72f;
            _groundScroll += scrollSpeed * deltaTime;
            HandlePointer();
            bool beforeGrounded = _wasGrounded;
            DinoScreen beforeScreen = _game.Screen;
            _game.Update(deltaTime);
            if (_game.Screen == DinoScreen.Playing)
            {
                if (beforeGrounded && !_game.IsGrounded)
                {
                    SpawnDustBurst(DinoGame.DinoX + 34f, _game.DinoY - 2f, 4, 0.8f);
                    _dustTimer = 0.16f;
                }
                else if (!beforeGrounded && _game.IsGrounded)
                {
                    SpawnDustBurst(DinoGame.DinoX + 10f, _game.DinoY - 2f, 6, 1.15f);
                }

                if (_game.IsGrounded && !_game.IsDucking)
                {
                    _dustTimer -= deltaTime;
                    if (_dustTimer <= 0f)
                    {
                        _dustTimer += 0.19f;
                        SpawnDustBurst(DinoGame.DinoX - 2f, _game.DinoY - 3f, 1, 0.55f);
                    }
                }
                else
                {
                    _dustTimer = 0f;
                }
            }
            else if (beforeScreen == DinoScreen.Playing && _game.Screen == DinoScreen.GameOver)
            {
                SpawnDustBurst(DinoGame.DinoX + 22f, _game.DinoY - 4f, 8, 1.25f);
            }

            _wasGrounded = _game.IsGrounded;
            UpdateDust(deltaTime);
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
        /// Starts the run
        /// </summary>
        private void StartRun()
        {
            _game.StartGame();
            _dust.Clear();
            _dustTimer = 0f;
            _wasGrounded = true;
        }

        /// <summary>
        /// Returns the to menu
        /// </summary>
        private void ReturnToMenu()
        {
            _game.ReturnToMenu();
            _dust.Clear();
            _dustTimer = 0f;
            _wasGrounded = true;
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
        /// Spawns the dust burst using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="scale">The scale</param>
        private void SpawnDustBurst(float x, float y, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                _dust.Add(new DustPuff
                {
                    X = x + (NextVisual() - 0.5f) * 24f,
                    Y = y - NextVisual() * 8f,
                    Vx = -24f - NextVisual() * 72f * scale,
                    Vy = -18f - NextVisual() * 46f * scale,
                    Size = (10f + NextVisual() * 10f) * scale,
                    Duration = 0.34f + NextVisual() * 0.26f
                });
            }
        }

        /// <summary>
        /// Updates the dust using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateDust(float deltaTime)
        {
            for (int i = _dust.Count - 1; i >= 0; i--)
            {
                DustPuff puff = _dust[i];
                puff.Age += deltaTime;
                puff.X += puff.Vx * deltaTime;
                puff.Y += puff.Vy * deltaTime;
                puff.Vy += 24f * deltaTime;
                if (puff.Age >= puff.Duration)
                {
                    _dust.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Nexts the visual
        /// </summary>
        /// <returns>The float</returns>
        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>
        /// Mods the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="span">The span</param>
        /// <returns>The float</returns>
        private static float Mod(float value, float span)
        {
            float result = value % span;
            return result < 0f ? result + span : result;
        }

        /// <summary>Draws the desert runner scene and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            DrawBackground(ui);
            DrawSky(ui);
            DrawGround(ui);
            if (_game.Screen == DinoScreen.Menu)
            {
                DrawMenu(ui);
                return;
            }

            DrawDust(ui);
            DrawObstacles(ui);
            DrawDino(ui);
            DrawHud(ui);
            if (_game.Screen == DinoScreen.Paused)
            {
                DrawOverlay(ui, 190);
                _game.PauseMenu.Draw(ui, 640f, 320f, "PAUSED");
            }
            else if (_game.Screen == DinoScreen.GameOver)
            {
                DrawOverlay(ui, 185);
                _game.GameOverMenu.Draw(ui, 640f, 360f, "GAME OVER");
                ui.Text("Score: " + _game.Score + "   Best: " + _game.BestScore, 640f, 570f,
                    new Color(58, 68, 82, 255), 1.4f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the background using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBackground(UiBatch ui)
        {
            if (_desertBackground != null)
            {
                ui.BackgroundImage(_desertBackground, 0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight, new Color(250, 242, 222, 255));
            }
        }

        /// <summary>
        /// Draws the sky using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSky(UiBatch ui)
        {
            if (_sun != null)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_visualTime * 1.5f);
                byte alpha = (byte) (205 + 35 * pulse);
                ui.Image(_sun, 1078f, 46f, 116f, 116f, WithAlpha(255, 255, 255, alpha), _visualTime * 5f);
            }

            float drift = _groundScroll * 0.08f;
            float span = DinoGame.DesignWidth + 360f;
            if (_cloudLarge != null)
            {
                float x = Mod(110f - drift, span) - 180f;
                ui.Image(_cloudLarge, x, 104f, 200f, 80f, new Color(255, 255, 255, 245));
            }

            if (_cloudSmall != null)
            {
                float x = Mod(760f - drift * 0.72f, span) - 180f;
                ui.Image(_cloudSmall, x, 164f, 158f, 66f, new Color(255, 255, 255, 230));
                float x2 = Mod(430f - drift * 1.18f, span) - 150f;
                ui.Image(_cloudSmall, x2, 54f, 118f, 49f, new Color(255, 255, 255, 210));
            }
        }

        /// <summary>
        /// Draws the ground using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGround(UiBatch ui)
        {
            ui.Rect(0f, DinoGame.GroundY, DinoGame.DesignWidth, DinoGame.DesignHeight - DinoGame.GroundY,
                new Color(222, 193, 151, 255));
            if (_groundTile != null)
            {
                const float tileWidth = 80f;
                float scroll = _groundScroll % tileWidth;
                for (float x = -scroll; x < DinoGame.DesignWidth; x += tileWidth)
                {
                    ui.Image(_groundTile, x, DinoGame.GroundY, tileWidth, 40f);
                }
            }
            else
            {
                ui.Rect(0f, DinoGame.GroundY, DinoGame.DesignWidth, 6f, new Color(157, 119, 81, 255));
                float scroll = _groundScroll % 80f;
                for (float x = -scroll; x < DinoGame.DesignWidth; x += 80f)
                {
                    ui.Line(x, DinoGame.GroundY + 28f, x + 28f, DinoGame.GroundY + 28f, 3f,
                        new Color(180, 145, 105, 255));
                }
            }
        }

        /// <summary>
        /// Draws the menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenu(UiBatch ui)
        {
            if (_cactusDouble != null)
            {
                ui.Image(_cactusDouble, 246f, DinoGame.GroundY - 58f, 54f, 58f);
            }

            if (_cactusCluster != null)
            {
                ui.Image(_cactusCluster, 976f, DinoGame.GroundY - 58f, 76f, 58f);
            }

            Image bird = _birdFrames[((int) (_visualTime * 7f)) & 1];
            if (bird != null)
            {
                float bob = (float) Math.Sin(_visualTime * 2.4f) * 6f;
                ui.Image(bird, 892f, 286f + bob, 90f, 51f);
            }

            Image hero = _dinoRun[((int) (_visualTime * 9f)) & 3];
            if (hero != null)
            {
                ui.Image(hero, 578f, 58f, 124f, 132f);
            }
            else if (_icon != null)
            {
                ui.Image(_icon, 578f, 68f, 124f, 124f);
            }
            else if (_dinoJump != null)
            {
                ui.Image(_dinoJump, 578f, 58f, 124f, 132f);
            }

            ui.Text("DINO RUN", 640f, 226f, new Color(54, 64, 76, 255), 4f, UiTextAlign.Center);
            ui.Text("Jump the cacti, duck the birds", 640f, 420f, new Color(86, 96, 108, 255), 1.4f, UiTextAlign.Center);
            ui.Text("BEST " + _game.BestScore, 1256f, 22f, new Color(72, 86, 104, 255), 1.5f, UiTextAlign.Right);
            _game.MainMenu.Draw(ui, 640f, 470f, "MAIN MENU");
        }

        /// <summary>
        /// Draws the dust using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDust(UiBatch ui)
        {
            for (int i = 0; i < _dust.Count; i++)
            {
                DustPuff puff = _dust[i];
                float t = Math.Max(0f, Math.Min(1f, puff.Age / Math.Max(0.001f, puff.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (210f * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                float size = puff.Size * (0.72f + t * 0.65f);
                if (_dustSprite != null)
                {
                    ui.Image(_dustSprite, puff.X - size * 0.5f, puff.Y - size * 0.5f, size, size,
                        WithAlpha(255, 247, 228, alpha));
                }
                else
                {
                    ui.Rect(puff.X - size * 0.5f, puff.Y - size * 0.5f, size, size,
                        WithAlpha(240, 221, 188, alpha));
                }
            }
        }

        /// <summary>
        /// Draws the dino using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDino(UiBatch ui)
        {
            Image sprite;
            float height;
            if (_game.Screen == DinoScreen.GameOver)
            {
                height = DinoGame.DinoHeight;
                sprite = _dinoHit ?? _dinoRun[0];
            }
            else if (_game.IsDucking && _game.IsGrounded)
            {
                height = DinoGame.DinoDuckHeight;
                sprite = _dinoDuck[((int) (_visualTime * 9f)) & 1];
            }
            else if (!_game.IsGrounded)
            {
                height = DinoGame.DinoHeight;
                sprite = _dinoJump ?? _dinoRun[1];
            }
            else
            {
                height = DinoGame.DinoHeight;
                int frameRate = (int) (8f + _game.Speed / 80f);
                sprite = _dinoRun[((int) (_visualTime * frameRate)) & 3];
            }

            float x = DinoGame.DinoX;
            float y = _game.DinoY - height;
            if (sprite != null)
            {
                ui.Image(sprite, x, y, DinoGame.DinoWidth, height);
            }
            else if (_icon != null)
            {
                ui.Image(_icon, x, y, DinoGame.DinoWidth, height);
            }
            else
            {
                ui.Rect(x, y, DinoGame.DinoWidth, height, new Color(58, 124, 88, 255));
                ui.Rect(x + DinoGame.DinoWidth - 16f, y + 10f, 7f, 7f, new Color(245, 245, 236, 255));
            }
        }

        /// <summary>
        /// Draws the obstacles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawObstacles(UiBatch ui)
        {
            int birdFrame = ((int) (_visualTime * 10f)) & 1;
            for (int i = 0; i < _game.Obstacles.Count; i++)
            {
                DinoObstacle obstacle = _game.Obstacles[i];
                if (obstacle.IsBird)
                {
                    Image bird = _birdFrames[birdFrame];
                    if (bird != null)
                    {
                        ui.Image(bird, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height);
                    }
                    else
                    {
                        ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(92, 76, 64, 255));
                        ui.Rect(obstacle.X - 10f, obstacle.Y + 8f, 14f, 7f, new Color(120, 86, 62, 255));
                    }
                }
                else
                {
                    Image cactus = obstacle.Width <= 40f
                        ? _cactusSingle
                        : obstacle.Width <= 64f ? _cactusDouble : _cactusCluster;
                    if (cactus != null)
                    {
                        ui.Image(cactus, obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height);
                    }
                    else
                    {
                        ui.Rect(obstacle.X, obstacle.Y, obstacle.Width, obstacle.Height, new Color(52, 104, 64, 255));
                        ui.Rect(obstacle.X + 6f, obstacle.Y + 8f, 6f, obstacle.Height - 16f,
                            new Color(76, 142, 86, 255));
                    }
                }
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            ui.Text("SCORE " + _game.Score, 24f, 22f, new Color(42, 48, 58, 255), 1.5f);
            ui.Text("BEST " + _game.BestScore, 1256f, 22f, new Color(72, 86, 104, 255), 1.5f, UiTextAlign.Right);
            ui.Text("SPACE / UP JUMP  •  DOWN DUCK  •  ESC PAUSE", 640f, 676f,
                new Color(86, 94, 102, 255), 1.2f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        private void DrawOverlay(UiBatch ui, int alpha)
        {
            if (_whiteOverlay != null)
            {
                ui.Image(_whiteOverlay, 0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight,
                    WithAlpha(244, 244, 236, (byte) alpha));
            }
            else
            {
                ui.Rect(0f, 0f, DinoGame.DesignWidth, DinoGame.DesignHeight,
                    new Color(244, 244, 236, alpha));
            }
        }
    }
}
