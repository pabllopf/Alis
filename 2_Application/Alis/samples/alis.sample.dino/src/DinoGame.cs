// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:DinoGame.cs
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

namespace Alis.Sample.Dino
{
    /// <summary>
    ///     Identifies which screen the Dino sample is showing.
    /// </summary>
    public enum DinoScreen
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

    /// <summary>
    ///     One obstacle in the endless-runner simulation.
    /// </summary>
    public sealed class DinoObstacle
    {
        /// <summary>Gets or sets X coordinate of the left edge.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets Y coordinate of the top edge.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets obstacle width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets obstacle height.</summary>
        public float Height { get; set; }

        /// <summary>Gets or sets whether the obstacle is a flying bird.</summary>
        public bool IsBird { get; set; }
    }

    /// <summary>
    ///     Deterministic endless-runner simulation inspired by the Dino sample: jump, duck,
    ///     scrolling cacti and birds, increasing speed and menu states.
    /// </summary>
    public sealed class DinoGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Ground line Y coordinate.</summary>
        public const float GroundY = 560f;

        /// <summary>Dino left X coordinate.</summary>
        public const float DinoX = 190f;

        /// <summary>Standing dino width.</summary>
        public const float DinoWidth = 62f;

        /// <summary>Standing dino height.</summary>
        public const float DinoHeight = 66f;

        /// <summary>Ducked dino height.</summary>
        public const float DinoDuckHeight = 38f;

        /// <summary>Gravity acceleration.</summary>
        public const float Gravity = 2700f;

        /// <summary>Jump impulse velocity.</summary>
        public const float JumpVelocity = -1010f;

        /// <summary>Initial scroll speed.</summary>
        public const float BaseSpeed = 330f;

        /// <summary>
        /// The dino obstacle
        /// </summary>
        private readonly List<DinoObstacle> _obstacles = new List<DinoObstacle>();
        /// <summary>
        /// The spawn timer
        /// </summary>
        private float _spawnTimer;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0xD1A02026u;

        /// <summary>Initializes the game in the main menu.</summary>
        public DinoGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            Screen = DinoScreen.Menu;
        }

        /// <summary>Gets the current screen.</summary>
        public DinoScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets dino bottom Y coordinate (feet height).</summary>
        public float DinoY { get; private set; } = GroundY;

        /// <summary>Gets dino vertical velocity.</summary>
        public float DinoVelocity { get; private set; }

        /// <summary>Gets whether the dino is on the ground.</summary>
        public bool IsGrounded => DinoVelocity == 0f && DinoY >= GroundY - 0.001f;

        /// <summary>Gets whether the dino is ducking.</summary>
        public bool IsDucking { get; private set; }

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets elapsed seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets scroll speed.</summary>
        public float Speed => BaseSpeed + Math.Min(320f, _elapsed * 9f);

        /// <summary>Gets active obstacles.</summary>
        public IReadOnlyList<DinoObstacle> Obstacles => _obstacles;

        /// <summary>Gets the current collision box.</summary>
        public void GetDinoBox(out float left, out float top, out float right, out float bottom)
        {
            float height = IsDucking && IsGrounded ? DinoDuckHeight : DinoHeight;
            left = DinoX;
            right = DinoX + DinoWidth;
            bottom = DinoY;
            top = DinoY - height;
        }

        /// <summary>Starts a new run.</summary>
        public void StartGame()
        {
            _obstacles.Clear();
            _elapsed = 0f;
            _spawnTimer = 0.75f;
            Score = 0;
            DinoY = GroundY;
            DinoVelocity = 0f;
            IsDucking = false;
            Screen = DinoScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = DinoScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == DinoScreen.Playing)
            {
                Screen = DinoScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == DinoScreen.Paused)
            {
                Screen = DinoScreen.Playing;
            }
        }

        /// <summary>Requests a jump when grounded.</summary>
        /// <returns>True when the jump started.</returns>
        public bool Jump()
        {
            if (Screen != DinoScreen.Playing || !IsGrounded)
            {
                return false;
            }

            DinoVelocity = JumpVelocity;
            return true;
        }

        /// <summary>Sets ducking state.</summary>
        /// <param name="ducking">True while down input is held.</param>
        public void SetDucking(bool ducking)
        {
            IsDucking = ducking && IsGrounded;
        }

        /// <summary>Advances the run.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Screen != DinoScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            Score += (int) Math.Max(1f, Speed * deltaTime * 0.035f);
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            DinoVelocity += Gravity * deltaTime;
            DinoY += DinoVelocity * deltaTime;
            if (DinoY >= GroundY)
            {
                DinoY = GroundY;
                DinoVelocity = 0f;
            }

            float speed = Speed;
            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                DinoObstacle obstacle = _obstacles[i];
                obstacle.X -= speed * deltaTime;
                if (obstacle.X + obstacle.Width < -20f)
                {
                    _obstacles.RemoveAt(i);
                    continue;
                }

                if (Overlaps(obstacle))
                {
                    Screen = DinoScreen.GameOver;
                    GameOverMenu.Select(0);
                    return;
                }
            }

            _spawnTimer -= deltaTime;
            while (_spawnTimer <= 0f)
            {
                SpawnRandomObstacle();
                _spawnTimer += Math.Max(0.72f, 1.42f - _elapsed * 0.012f);
            }
        }

        /// <summary>Adds a deterministic obstacle for tests.</summary>
        /// <param name="x">Left X coordinate.</param>
        /// <param name="y">Top Y coordinate.</param>
        /// <param name="width">Obstacle width.</param>
        /// <param name="height">Obstacle height.</param>
        /// <param name="isBird">True for a flying bird.</param>
        internal void SpawnObstacle(float x, float y, float width, float height, bool isBird)
        {
            _obstacles.Add(new DinoObstacle { X = x, Y = y, Width = width, Height = height, IsBird = isBird });
        }

        /// <summary>Sets the dino vertical state for deterministic tests.</summary>
        /// <param name="y">Feet Y coordinate.</param>
        /// <param name="velocity">Vertical velocity.</param>
        internal void SetDinoState(float y, float velocity)
        {
            DinoY = y;
            DinoVelocity = velocity;
        }

        /// <summary>
        /// Overlapses the obstacle
        /// </summary>
        /// <param name="obstacle">The obstacle</param>
        /// <returns>The bool</returns>
        private bool Overlaps(DinoObstacle obstacle)
        {
            GetDinoBox(out float left, out float top, out float right, out float bottom);
            return left < obstacle.X + obstacle.Width &&
                   right > obstacle.X &&
                   top < obstacle.Y + obstacle.Height &&
                   bottom > obstacle.Y;
        }

        /// <summary>
        /// Spawns the random obstacle
        /// </summary>
        private void SpawnRandomObstacle()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            int roll = (int) (_randomState % 100);
            if (roll < 24 && _elapsed > 12f)
            {
                float birdY = GroundY - 64f - NextRandom() % 110;
                SpawnObstacle(DesignWidth + 30f, birdY, 60f, 34f, true);
                return;
            }

            float width = roll < 55 ? 34f : roll < 82 ? 54f : 76f;
            SpawnObstacle(DesignWidth + 30f, GroundY - 58f, width, 58f, false);
        }

        /// <summary>
        /// Nexts the random
        /// </summary>
        /// <returns>The random state</returns>
        private uint NextRandom()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            return _randomState;
        }
    }
}
