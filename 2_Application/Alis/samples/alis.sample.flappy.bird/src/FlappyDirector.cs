// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:FlappyDirector.cs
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

namespace Alis.Sample.Flappy.Bird
{
    /// <summary>
    ///     Immediate-mode presentation and input director for Flappy Bird using the original sample art and audio.
    /// </summary>
    public sealed class FlappyDirector : ImmediateModeGame
    {
        /// <summary>
        /// The flappy game
        /// </summary>
        private readonly FlappyGame _game = new FlappyGame();
        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The background
        /// </summary>
        private Image _background;
        /// <summary>
        /// The base
        /// </summary>
        private Image _base;
        /// <summary>
        /// The bird down
        /// </summary>
        private Image _birdDown;
        /// <summary>
        /// The bird mid
        /// </summary>
        private Image _birdMid;
        /// <summary>
        /// The bird up
        /// </summary>
        private Image _birdUp;
        /// <summary>
        /// The pipe
        /// </summary>
        private Image _pipe;
        /// <summary>
        /// The message
        /// </summary>
        private Image _message;
        /// <summary>
        /// The game over art
        /// </summary>
        private Image _gameOverArt;
        /// <summary>
        /// The animation time
        /// </summary>
        private float _animationTime;
        /// <summary>
        /// The death sound played
        /// </summary>
        private bool _deathSoundPlayed;

        /// <summary>Gets the pure game simulation.</summary>
        public FlappyGame Game => _game;

        /// <inheritdoc />
        protected override float DesignWidth => FlappyGame.DesignWidth;

        /// <inheritdoc />
        protected override float DesignHeight => FlappyGame.DesignHeight;

        /// <summary>Loads Flappy Bird assets and starts the soundtrack.</summary>
        protected override void OnGameStart()
        {
            _background = TryLoadImage("background-day.bmp");
            _base = TryLoadImage("base.bmp");
            _birdDown = TryLoadImage("bluebird-down_flap.bmp");
            _birdMid = TryLoadImage("bluebird-mid_flap.bmp");
            _birdUp = TryLoadImage("bluebird-up_flap.bmp");
            _pipe = TryLoadImage("pipe-green.bmp");
            _message = TryLoadImage("message.bmp");
            _gameOverArt = TryLoadImage("gameover.bmp");
            _music = CreateAudioSource("main_theme.wav", true, 45f);
            try
            {
                _music.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Updates the simulation and pointer menus.</summary>
        /// <param name="deltaTime">Frame delta time.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _animationTime += deltaTime;
            if (Context != null && Context.Pointer.WasPressed(PointerButton.Left))
            {
                Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
                if (_game.Screen == FlappyScreen.Playing)
                {
                    Flap();
                }
                else
                {
                    HandlePointerClick(logical);
                }
            }

            if (_game.Screen == FlappyScreen.Playing)
            {
                int before = _game.Score;
                _game.Update(deltaTime);
                if (_game.Score > before)
                {
                    PlaySound("point.wav", 80f);
                }

                if (_game.Screen == FlappyScreen.GameOver)
                {
                    TriggerDeathSound();
                }
            }
            else if (_game.Screen == FlappyScreen.GameOver)
            {
                TriggerDeathSound();
            }
        }

        /// <summary>Handles keyboard controls for flapping and menus.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11 || key == ConsoleKey.F)
            {
                ToggleFullscreen();
                return;
            }

            switch (_game.Screen)
            {
                case FlappyScreen.Menu:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateMenuItem(_game.MainMenu.SelectedItem);
                    }
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.MainMenu.MoveSelection(-1);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.MainMenu.MoveSelection(1);
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        Context?.Exit();
                    }

                    break;
                case FlappyScreen.Playing:
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        Flap();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Pause();
                    }

                    break;
                case FlappyScreen.Paused:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivatePauseItem(_game.PauseMenu.SelectedItem);
                    }
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.PauseMenu.MoveSelection(-1);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.PauseMenu.MoveSelection(1);
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.Resume();
                    }

                    break;
                case FlappyScreen.GameOver:
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ActivateGameOverItem(_game.GameOverMenu.SelectedItem);
                    }
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.GameOverMenu.MoveSelection(-1);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.GameOverMenu.MoveSelection(1);
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        _game.ReturnToMenu();
                    }

                    break;
            }
        }

        /// <summary>Stops the soundtrack on exit.</summary>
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
        /// Flaps this instance
        /// </summary>
        private void Flap()
        {
            if (_game.Flap())
            {
                PlaySound("wing.wav", 75f);
            }
        }

        /// <summary>
        /// Triggers the death sound
        /// </summary>
        private void TriggerDeathSound()
        {
            if (_deathSoundPlayed)
            {
                return;
            }

            _deathSoundPlayed = true;
            PlaySound("die.wav", 80f);
        }

        /// <summary>
        /// Activates the menu item using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void ActivateMenuItem(string item)
        {
            if (item == "Play")
            {
                _deathSoundPlayed = false;
                _game.StartGame();
            }
            else if (item == "Quit")
            {
                Context?.Exit();
            }
        }

        /// <summary>
        /// Activates the pause item using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void ActivatePauseItem(string item)
        {
            if (item == "Resume")
            {
                _game.Resume();
            }
            else if (item == "Restart")
            {
                _deathSoundPlayed = false;
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Activates the game over item using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        private void ActivateGameOverItem(string item)
        {
            if (item == "Try Again")
            {
                _deathSoundPlayed = false;
                _game.StartGame();
            }
            else if (item == "Main Menu")
            {
                _game.ReturnToMenu();
            }
        }

        /// <summary>
        /// Handles the pointer click using the specified point
        /// </summary>
        /// <param name="point">The point</param>
        private void HandlePointerClick(Vector2F point)
        {
            if (_game.Screen == FlappyScreen.Menu)
            {
                int hit = _game.MainMenu.HitTest(point.X, point.Y, FlappyGame.DesignWidth * 0.5f, 640f);
                if (hit >= 0)
                {
                    _game.MainMenu.Select(hit);
                    ActivateMenuItem(_game.MainMenu.SelectedItem);
                }
            }
            else if (_game.Screen == FlappyScreen.Paused)
            {
                int hit = _game.PauseMenu.HitTest(point.X, point.Y, FlappyGame.DesignWidth * 0.5f, 400f);
                if (hit >= 0)
                {
                    _game.PauseMenu.Select(hit);
                    ActivatePauseItem(_game.PauseMenu.SelectedItem);
                }
            }
            else if (_game.Screen == FlappyScreen.GameOver)
            {
                int hit = _game.GameOverMenu.HitTest(point.X, point.Y, FlappyGame.DesignWidth * 0.5f, 500f);
                if (hit >= 0)
                {
                    _game.GameOverMenu.Select(hit);
                    ActivateGameOverItem(_game.GameOverMenu.SelectedItem);
                }
            }
        }

        /// <summary>Draws the background, pipes, bird and menus in logical coordinates.</summary>
        /// <param name="ui">UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            if (_background != null)
            {
                ui.BackgroundImage(_background, 0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight);
            }
            else
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight, new Color(141, 212, 247, 255));
            }

            DrawPipes(ui);
            DrawGround(ui);
            DrawBird(ui);
            ui.Text(_game.Score.ToString(), FlappyGame.DesignWidth * 0.5f, 72f, Color.White, 3f, UiTextAlign.Center);
            if (_game.Screen == FlappyScreen.Playing)
            {
                ui.Text("SPACE FLAP  •  ESC PAUSE  •  F11 FULLSCREEN", FlappyGame.DesignWidth * 0.5f, 24f,
                    new Color(255, 255, 255, 220), 1.1f, UiTextAlign.Center);
            }
            else if (_game.Screen == FlappyScreen.Menu)
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight, new Color(0, 0, 0, 90));
                if (_message != null)
                {
                    ui.Image(_message, FlappyGame.DesignWidth * 0.5f - 150f, 70f, 300f, 435f);
                }

                ui.Text("FLAPPY BIRD", FlappyGame.DesignWidth * 0.5f, 30f, new Color(255, 245, 180, 255), 2.4f, UiTextAlign.Center);
                _game.MainMenu.Draw(ui, FlappyGame.DesignWidth * 0.5f, 640f, "MAIN MENU", null, 360f, 54f, 12f, 62f);
            }
            else if (_game.Screen == FlappyScreen.Paused)
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight, new Color(0, 0, 0, 150));
                _game.PauseMenu.Draw(ui, FlappyGame.DesignWidth * 0.5f, 400f, "PAUSED", null, 360f, 54f, 12f, 62f);
            }
            else if (_game.Screen == FlappyScreen.GameOver)
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight, new Color(0, 0, 0, 140));
                if (_gameOverArt != null)
                {
                    ui.Image(_gameOverArt, FlappyGame.DesignWidth * 0.5f - 192f, 190f, 384f, 84f);
                }

                ui.Text("SCORE " + _game.Score + "   BEST " + _game.BestScore, FlappyGame.DesignWidth * 0.5f, 310f,
                    new Color(255, 245, 200, 255), 1.5f, UiTextAlign.Center);
                _game.GameOverMenu.Draw(ui, FlappyGame.DesignWidth * 0.5f, 500f, "GAME OVER", null, 360f, 54f, 12f, 62f);
            }

            bool fullscreen = Context?.GraphicManager != null && Context.GraphicManager.IsFullscreen;
            ui.Text(fullscreen ? "F11 / F  EXIT FULLSCREEN" : "F11 / F  FULLSCREEN",
                FlappyGame.DesignWidth * 0.5f, 962f, new Color(74, 50, 24, 235), 1.05f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the pipes using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPipes(UiBatch ui)
        {
            for (int i = 0; i < _game.Pipes.Count; i++)
            {
                FlappyPipe pipe = _game.Pipes[i];
                float gapTop = pipe.GapCenter - pipe.GapSize * 0.5f;
                float gapBottom = pipe.GapCenter + pipe.GapSize * 0.5f;
                float pipeWidth = 92f;
                if (_pipe != null)
                {
                    float topHeight = gapTop;
                    if (topHeight > 0f)
                    {
                        ui.Image(_pipe, pipe.X - pipeWidth * 0.5f, 0f, pipeWidth, topHeight, null, 180f);
                    }

                    float bottomHeight = FlappyGame.GroundY - gapBottom;
                    if (bottomHeight > 0f)
                    {
                        ui.Image(_pipe, pipe.X - pipeWidth * 0.5f, gapBottom, pipeWidth, bottomHeight);
                    }
                }
                else
                {
                    ui.Rect(pipe.X - pipeWidth * 0.5f, 0f, pipeWidth, gapTop, new Color(72, 170, 82, 255));
                    ui.Rect(pipe.X - pipeWidth * 0.5f, gapBottom, pipeWidth, FlappyGame.GroundY - gapBottom, new Color(72, 170, 82, 255));
                }
            }
        }

        /// <summary>
        /// Draws the ground using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGround(UiBatch ui)
        {
            float scroll = (float) ((_animationTime * 155f) % 336f);
            if (_base != null)
            {
                ui.Image(_base, -scroll, FlappyGame.GroundY, 336f, FlappyGame.DesignHeight - FlappyGame.GroundY);
                ui.Image(_base, 336f - scroll, FlappyGame.GroundY, 336f, FlappyGame.DesignHeight - FlappyGame.GroundY);
                ui.Image(_base, 672f - scroll, FlappyGame.GroundY, 336f, FlappyGame.DesignHeight - FlappyGame.GroundY);
            }
            else
            {
                ui.Rect(0f, FlappyGame.GroundY, FlappyGame.DesignWidth, FlappyGame.DesignHeight - FlappyGame.GroundY, new Color(214, 188, 92, 255));
            }
        }

        /// <summary>
        /// Draws the bird using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBird(UiBatch ui)
        {
            Image frame = _birdDown;
            int phase = (int) (_animationTime * 10f) % 3;
            if (phase == 1)
            {
                frame = _birdMid;
            }
            else if (phase == 2)
            {
                frame = _birdUp;
            }

            float x = FlappyGame.BirdX - FlappyGame.BirdWidth * 0.5f;
            float y = _game.BirdY - FlappyGame.BirdHeight * 0.5f;
            if (frame != null)
            {
                ui.Image(frame, x, y, FlappyGame.BirdWidth, FlappyGame.BirdHeight, null, _game.BirdRotation);
            }
            else
            {
                ui.Rect(x, y, FlappyGame.BirdWidth, FlappyGame.BirdHeight, new Color(255, 200, 60, 255));
            }
        }
    }
}
