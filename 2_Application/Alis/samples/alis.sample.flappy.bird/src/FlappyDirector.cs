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
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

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
        /// <summary>Feathers, sparkles and crash debris.</summary>
        private readonly List<FlappyParticle> _particles = new List<FlappyParticle>();
        /// <summary>Remaining golden milestone flash.</summary>
        private float _milestoneFlash;
        /// <summary>Remaining crash flash.</summary>
        private float _hitFlash;
        /// <summary>Score popup timer.</summary>
        private float _popupTime;
        /// <summary>Score popup text.</summary>
        private string _popupText = string.Empty;
        /// <summary>Feather trail emission timer while flying.</summary>
        private float _trailTimer;
        /// <summary>Deterministic visual random state.</summary>
        private uint _visualRandom = 0xF1A99EEDu;
        /// <summary>Remaining crash shake time.</summary>
        private float _shakeTime;
        /// <summary>Current score flash pulse.</summary>
        private float _scorePulse;

        private sealed class FlappyParticle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Vx { get; set; }
            public float Vy { get; set; }
            public float Age { get; set; }
            public float Duration { get; set; }
            public float Size { get; set; }
            public float Rotation { get; set; }
            public float RotationSpeed { get; set; }
            public Color Color { get; set; }
            public bool Feather { get; set; }
            public bool Ring { get; set; }
        }

        /// <summary>Gets the pure game simulation.</summary>
        public FlappyGame Game => _game;

        /// <inheritdoc />
        protected override float DesignWidth => FlappyGame.DesignWidth;

        /// <inheritdoc />
        protected override float DesignHeight => FlappyGame.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static FlappyDirector()
        {
            SampleLocalization.Initialize(typeof(FlappyDirector).Assembly);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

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
            _scorePulse = Math.Max(0f, _scorePulse - deltaTime);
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
                HandleGameEvent(_game.LastEvent);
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

            UpdateTrail(deltaTime);
            UpdateParticles(deltaTime);
            if (_milestoneFlash > 0f)
            {
                _milestoneFlash = Math.Max(0f, _milestoneFlash - deltaTime);
            }

            if (_hitFlash > 0f)
            {
                _hitFlash = Math.Max(0f, _hitFlash - deltaTime);
            }

            if (_popupTime > 0f)
            {
                _popupTime = Math.Max(0f, _popupTime - deltaTime);
            }

            if (_shakeTime > 0f)
            {
                _shakeTime = Math.Max(0f, _shakeTime - deltaTime);
            }
        }

        /// <summary>Handles keyboard controls for flapping and menus.</summary>
        /// <param name="key">Pressed key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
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
                        PlaySound("menu.wav", 42f);
                        ActivateMenuItem(_game.MainMenu.SelectedItem);
                    }
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
                    {
                        _game.MainMenu.MoveSelection(-1);
                        PlaySound("menu.wav", 28f);
                    }
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
                    {
                        _game.MainMenu.MoveSelection(1);
                        PlaySound("menu.wav", 28f);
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
                PlaySound("wing.wav", 72f);
                PlaySound("swoosh.wav", 34f);
                SpawnFeatherBurst(FlappyGame.BirdX - 10f, _game.BirdY + 6f, 3, 0.65f);
            }
        }

        private void ResetVisualFeedback()
        {
            _particles.Clear();
            _milestoneFlash = 0f;
            _hitFlash = 0f;
            _popupTime = 0f;
            _scorePulse = 0f;
            _shakeTime = 0f;
            _trailTimer = 0f;
        }

        private void HandleGameEvent(FlappyEvent gameEvent)
        {
            if (gameEvent == FlappyEvent.Score)
            {
                _scorePulse = 0.35f;
                _popupText = "+1";
                _popupTime = 0.75f;
                SpawnSparkBurst(FlappyGame.BirdX + 54f, _game.BirdY, 7, new Color(255, 232, 140, 255), 0.9f);
            }
            else if (gameEvent == FlappyEvent.Milestone)
            {
                _scorePulse = 0.55f;
                _milestoneFlash = 0.42f;
                _popupText = _game.Score + "!";
                _popupTime = 0.95f;
                PlaySound("milestone.wav", 68f);
                SpawnSparkBurst(_game.LastEventX, _game.LastEventY, 14, new Color(255, 214, 96, 255), 1.25f);
                SpawnRing(_game.LastEventX, _game.LastEventY, 84f, 0.42f, new Color(255, 230, 140, 255));
            }
            else if (gameEvent == FlappyEvent.Hit)
            {
                _hitFlash = 0.35f;
                _shakeTime = 0.38f;
                PlaySound("hit.wav", 78f);
                SpawnFeatherBurst(_game.LastEventX, _game.LastEventY, 12, 1.25f);
                SpawnSparkBurst(_game.LastEventX, _game.LastEventY, 8, new Color(255, 204, 124, 255), 1.2f);
            }
        }

        private void UpdateTrail(float deltaTime)
        {
            if (_game.Screen != FlappyScreen.Playing)
            {
                return;
            }

            _trailTimer -= deltaTime;
            if (_trailTimer > 0f)
            {
                return;
            }

            _trailTimer = 0.055f;
            _particles.Add(new FlappyParticle
            {
                X = FlappyGame.BirdX - FlappyGame.BirdWidth * 0.38f,
                Y = _game.BirdY + (NextVisual() - 0.5f) * 12f,
                Vx = -50f - NextVisual() * 35f,
                Vy = 12f + NextVisual() * 24f,
                Size = 6f + NextVisual() * 4f,
                Duration = 0.35f + NextVisual() * 0.15f,
                Color = new Color(255, 244, 220, 200)
            });
        }

        private void SpawnFeatherBurst(float x, float y, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                _particles.Add(new FlappyParticle
                {
                    X = x + (NextVisual() - 0.5f) * 24f,
                    Y = y + (NextVisual() - 0.5f) * 20f,
                    Vx = -35f + NextVisual() * 90f,
                    Vy = -70f - NextVisual() * 90f * scale,
                    Size = 8f + NextVisual() * 8f,
                    Duration = 0.55f + NextVisual() * 0.4f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -340f + NextVisual() * 680f,
                    Color = new Color(255, 246, 220, 245),
                    Feather = true
                });
            }
        }

        private void SpawnSparkBurst(float x, float y, int count, Color color, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = NextVisual() * (float) Math.PI * 2f;
                float speed = (45f + NextVisual() * 110f) * scale;
                _particles.Add(new FlappyParticle
                {
                    X = x + (NextVisual() - 0.5f) * 24f,
                    Y = y + (NextVisual() - 0.5f) * 24f,
                    Vx = (float) Math.Cos(angle) * speed,
                    Vy = (float) Math.Sin(angle) * speed - 18f,
                    Size = 7f + NextVisual() * 6f,
                    Duration = 0.32f + NextVisual() * 0.28f,
                    Rotation = NextVisual() * 360f,
                    RotationSpeed = -220f + NextVisual() * 440f,
                    Color = color
                });
            }
        }

        private void SpawnRing(float x, float y, float size, float duration, Color color)
        {
            _particles.Add(new FlappyParticle
            {
                X = x,
                Y = y,
                Size = size,
                Duration = duration,
                Color = color,
                Ring = true
            });
        }

        private void UpdateParticles(float deltaTime)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FlappyParticle particle = _particles[i];
                particle.Age += deltaTime;
                particle.X += particle.Vx * deltaTime;
                particle.Y += particle.Vy * deltaTime;
                particle.Vy += (particle.Feather ? 135f : 190f) * deltaTime;
                particle.Rotation += particle.RotationSpeed * deltaTime;
                if (particle.Age >= particle.Duration)
                {
                    _particles.RemoveAt(i);
                }
            }
        }

        private void DrawParticles(UiBatch ui)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                FlappyParticle particle = _particles[i];
                float t = Math.Max(0f, Math.Min(1f, particle.Age / Math.Max(0.001f, particle.Duration)));
                byte alpha = (byte) Math.Max(0, Math.Min(255, (int) (particle.Color.A * (1f - t) * (1f - t))));
                if (alpha == 0)
                {
                    continue;
                }

                Color color = new Color(particle.Color.R, particle.Color.G, particle.Color.B, (int) alpha);
                if (particle.Ring)
                {
                    DrawRing(ui, particle.X, particle.Y, particle.Size * (0.25f + 0.75f * t), color);
                    continue;
                }

                float size = particle.Size * (1f - t * 0.4f);
                if (particle.Feather)
                {
                    float radians = particle.Rotation * (float) Math.PI / 180f;
                    float dx = (float) Math.Cos(radians) * size;
                    float dy = (float) Math.Sin(radians) * size * 0.55f;
                    ui.Line(particle.X - dx, particle.Y - dy, particle.X + dx, particle.Y + dy, 3f, color);
                }
                else
                {
                    ui.Rect(particle.X - size * 0.5f, particle.Y - size * 0.5f, size, size, color);
                }
            }
        }

        private static void DrawRing(UiBatch ui, float centerX, float centerY, float radius, Color color)
        {
            const int segments = 24;
            float previousX = centerX + radius;
            float previousY = centerY;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float x = centerX + (float) Math.Cos(angle) * radius;
                float y = centerY + (float) Math.Sin(angle) * radius;
                ui.Line(previousX, previousY, x, y, 2.5f, color);
                previousX = x;
                previousY = y;
            }
        }

        private float NextVisual()
        {
            _visualRandom = _visualRandom * 1664525u + 1013904223u;
            return (_visualRandom >> 8 & 0x00FFFFFFu) / 16777216f;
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
                ResetVisualFeedback();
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
                ResetVisualFeedback();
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
                ResetVisualFeedback();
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
            DrawParticles(ui);
            Color scoreColor = _scorePulse > 0f ? new Color(255, 236, 150, 255) : Color.White;
            float scoreScale = 3f + _scorePulse * 0.8f;
            ui.Text(_game.Score.ToString(), FlappyGame.DesignWidth * 0.5f, 72f - _scorePulse * 10f, scoreColor,
                scoreScale, UiTextAlign.Center);
            if (_popupTime > 0f && !string.IsNullOrEmpty(_popupText))
            {
                float alpha = Math.Min(1f, _popupTime * 2.4f);
                ui.Text(_popupText, FlappyGame.BirdX + 42f, _game.BirdY - 56f - (0.95f - _popupTime) * 36f,
                    new Color(255, 238, 154, (int) (255 * alpha)), 1.25f, UiTextAlign.Center);
            }

            if (_milestoneFlash > 0f)
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight,
                    new Color(255, 228, 130, (int) Math.Min(65f, _milestoneFlash * 155f)));
            }

            if (_hitFlash > 0f)
            {
                ui.Rect(0f, 0f, FlappyGame.DesignWidth, FlappyGame.DesignHeight,
                    new Color(255, 92, 76, (int) Math.Min(120f, _hitFlash * 340f)));
            }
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
