// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:FlappyGame.cs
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
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Flappy.Bird
{
    /// <summary>
    ///     Identifies which screen the Flappy Bird sample is showing.
    /// </summary>
    public enum FlappyScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active run.</summary>
        Playing,

        /// <summary>Paused run.</summary>
        Paused,

        /// <summary>Finished run.</summary>
        GameOver
    }

    /// <summary>Gameplay events emitted for audio and visual feedback.</summary>
    public enum FlappyEvent
    {
        /// <summary>No event.</summary>
        None,
        /// <summary>The bird flapped.</summary>
        Flap,
        /// <summary>A pipe was cleared.</summary>
        Score,
        /// <summary>A five-point milestone was reached.</summary>
        Milestone,
        /// <summary>The bird crashed or hit the ground.</summary>
        Hit
    }

    /// <summary>
    ///     One pair of obstacles in the Flappy Bird simulation.
    /// </summary>
    public sealed class FlappyPipe
    {
        /// <summary>Gets or sets the pipe center X coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the gap center Y coordinate.</summary>
        public float GapCenter { get; set; }

        /// <summary>Gets or sets the gap height.</summary>
        public float GapSize { get; set; } = 210f;

        /// <summary>Gets or sets whether the pipe has already awarded a point.</summary>
        public bool Scored { get; set; }
    }

    /// <summary>
    ///     Deterministic Flappy Bird simulation with gravity, flap impulses, scrolling
    ///     obstacle pairs, scoring, collision detection and menus.
    /// </summary>
    public sealed class FlappyGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 576f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 1024f;

        /// <summary>Ground top Y coordinate.</summary>
        public const float GroundY = 892f;

        /// <summary>Bird horizontal center.</summary>
        public const float BirdX = 170f;

        /// <summary>Bird collision width.</summary>
        public const float BirdWidth = 68f;

        /// <summary>Bird collision height.</summary>
        public const float BirdHeight = 48f;

        /// <summary>Downward acceleration in logical pixels per second squared.</summary>
        public const float Gravity = 1480f;

        /// <summary>Flap impulse velocity in logical pixels per second.</summary>
        public const float FlapVelocity = -520f;

        /// <summary>Initial obstacle scroll speed.</summary>
        public const float BaseSpeed = 205f;

        /// <summary>
        /// The flappy pipe
        /// </summary>
        private readonly List<FlappyPipe> _pipes = new List<FlappyPipe>();
        /// <summary>
        /// The spawn timer
        /// </summary>
        private float _spawnTimer;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The pipe timer
        /// </summary>
        private float _pipeTimer;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x51F15EEDu;

        /// <summary>Initializes the game in the main menu.</summary>
        public FlappyGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            Screen = FlappyScreen.Menu;
            BirdY = DesignHeight * 0.42f;
        }

        /// <summary>Gets the current screen.</summary>
        public FlappyScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the bird center Y coordinate.</summary>
        public float BirdY { get; private set; }

        /// <summary>Gets the bird vertical velocity.</summary>
        public float BirdVelocity { get; private set; }

        /// <summary>Gets the current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets elapsed seconds in the current run.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets active pipes.</summary>
        public IReadOnlyList<FlappyPipe> Pipes => _pipes;

        /// <summary>Gets the most recent event for presentation/audio.</summary>
        public FlappyEvent LastEvent { get; private set; }

        /// <summary>Gets the event world X coordinate.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the event world Y coordinate.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Gets current horizontal scroll speed.</summary>
        public float Speed => BaseSpeed + Math.Min(160f, _elapsed * 7f);

        /// <summary>Gets the current visual rotation in degrees.</summary>
        public float BirdRotation
        {
            get
            {
                float angle = BirdVelocity * 0.07f;
                if (angle < -25f)
                {
                    return -25f;
                }

                return angle > 75f ? 75f : angle;
            }
        }

        /// <summary>Starts a fresh run.</summary>
        public void StartGame()
        {
            _pipes.Clear();
            _elapsed = 0f;
            _spawnTimer = 0.35f;
            _pipeTimer = 0f;
            Score = 0;
            BirdY = DesignHeight * 0.42f;
            BirdVelocity = 0f;
            LastEvent = FlappyEvent.None;
            LastEventX = BirdX;
            LastEventY = BirdY;
            Screen = FlappyScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = FlappyScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == FlappyScreen.Playing)
            {
                Screen = FlappyScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == FlappyScreen.Paused)
            {
                Screen = FlappyScreen.Playing;
            }
        }

        /// <summary>Applies a flap impulse.</summary>
        /// <returns>True when the game was playing and the river took the input.</returns>
        public bool Flap()
        {
            if (Screen != FlappyScreen.Playing)
            {
                return false;
            }

            BirdVelocity = FlapVelocity;
            LastEvent = FlappyEvent.Flap;
            LastEventX = BirdX;
            LastEventY = BirdY;
            return true;
        }

        /// <summary>Advances the active run.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Screen != FlappyScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            LastEvent = FlappyEvent.None;
            _elapsed += deltaTime;
            BirdVelocity = Math.Min(820f, BirdVelocity + Gravity * deltaTime);
            BirdY += BirdVelocity * deltaTime;
            if (BirdY < 28f)
            {
                BirdY = 28f;
                BirdVelocity = 0f;
            }

            if (BirdY + BirdHeight * 0.5f >= GroundY)
            {
                BirdY = GroundY - BirdHeight * 0.5f;
                EndRun();
                return;
            }

            float speed = Speed;
            for (int i = _pipes.Count - 1; i >= 0; i--)
            {
                FlappyPipe pipe = _pipes[i];
                pipe.X -= speed * deltaTime;
                if (!pipe.Scored && pipe.X + 52f < BirdX - BirdWidth * 0.5f)
                {
                    pipe.Scored = true;
                    Score++;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    LastEvent = Score % 5 == 0 ? FlappyEvent.Milestone : FlappyEvent.Score;
                    LastEventX = pipe.X;
                    LastEventY = pipe.GapCenter;
                }

                if (pipe.X < -120f)
                {
                    _pipes.RemoveAt(i);
                    continue;
                }

                if (CollidesWithPipe(pipe))
                {
                    EndRun();
                    return;
                }
            }

            _spawnTimer -= deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnPipe(DesignWidth + 80f, NextGapCenter());
                _spawnTimer += Math.Max(1.15f, 1.75f - _elapsed * 0.02f);
            }

            _pipeTimer += deltaTime;
        }

        /// <summary>Adds a pipe at a deterministic position for tests or scripted waves.</summary>
        /// <param name="x">Pipe center X.</param>
        /// <param name="gapCenter">Gap center Y.</param>
        /// <param name="gapSize">Gap height.</param>
        internal void SpawnPipe(float x, float gapCenter, float gapSize = 210f)
        {
            _pipes.Add(new FlappyPipe { X = x, GapCenter = gapCenter, GapSize = gapSize });
        }

        /// <summary>Sets the bird state for deterministic tests.</summary>
        /// <param name="y">Bird center Y.</param>
        /// <param name="velocity">Bird velocity.</param>
        internal void SetBirdState(float y, float velocity)
        {
            BirdY = y;
            BirdVelocity = velocity;
        }

        /// <summary>Removes all pipes for deterministic tests.</summary>
        internal void ClearPipesForTest()
        {
            _pipes.Clear();
        }

        /// <summary>
        /// Collideses the with pipe using the specified pipe
        /// </summary>
        /// <param name="pipe">The pipe</param>
        /// <returns>The bool</returns>
        private bool CollidesWithPipe(FlappyPipe pipe)
        {
            float birdLeft = BirdX - BirdWidth * 0.38f;
            float birdRight = BirdX + BirdWidth * 0.38f;
            float birdTop = BirdY - BirdHeight * 0.36f;
            float birdBottom = BirdY + BirdHeight * 0.36f;
            float pipeLeft = pipe.X - 41f;
            float pipeRight = pipe.X + 41f;
            if (birdRight < pipeLeft || birdLeft > pipeRight)
            {
                return false;
            }

            float gapTop = pipe.GapCenter - pipe.GapSize * 0.5f;
            float gapBottom = pipe.GapCenter + pipe.GapSize * 0.5f;
            return birdTop < gapTop || birdBottom > gapBottom;
        }

        /// <summary>
        /// Nexts the gap center
        /// </summary>
        /// <returns>The float</returns>
        private float NextGapCenter()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            float fraction = (float) (_randomState % 10000) / 10000f;
            return 270f + fraction * 360f;
        }

        /// <summary>
        /// Ends the run
        /// </summary>
        private void EndRun()
        {
            LastEvent = FlappyEvent.Hit;
            LastEventX = BirdX;
            LastEventY = BirdY;
            Screen = FlappyScreen.GameOver;
            GameOverMenu.Select(0);
        }
    }
}
