// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SnakeGame.cs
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

namespace Alis.Sample.Snake
{
    /// <summary>
    ///     Identifies one logical grid cell used by the Snake simulation.
    /// </summary>
    public readonly struct SnakePoint : IEquatable<SnakePoint>
    {
        /// <summary>Initializes a grid coordinate.</summary>
        /// <param name="x">Column index.</param>
        /// <param name="y">Row index.</param>
        public SnakePoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Gets the column index.</summary>
        public int X { get; }

        /// <summary>Gets the row index.</summary>
        public int Y { get; }

        /// <summary>Compares two points.</summary>
        /// <param name="other">Other point.</param>
        /// <returns>True when both coordinates match.</returns>
        public bool Equals(SnakePoint other) => X == other.X && Y == other.Y;

        /// <summary>Compares two points.</summary>
        /// <param name="obj">Other object.</param>
        /// <returns>True when the object is an equal point.</returns>
        public override bool Equals(object obj) => obj is SnakePoint other && Equals(other);

        /// <summary>Gets a hash code for the point.</summary>
        /// <returns>The hash code.</returns>
        public override int GetHashCode() => unchecked ((X * 397) ^ Y);
    }

    /// <summary>
    ///     Identifies which screen the Snake sample is showing.
    /// </summary>
    public enum SnakeScreen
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

    /// <summary>Gameplay events emitted for audio and particle feedback.</summary>
    public enum SnakeEvent
    {
        /// <summary>No event.</summary>
        None,
        /// <summary>Food was eaten and the snake grew.</summary>
        Eat,
        /// <summary>The run ended.</summary>
        Die
    }

    /// <summary>
    ///     Pure deterministic Snake simulation with wall and self collisions, food spawning,
    ///     score progression and screen state.
    /// </summary>
    public sealed class SnakeGame
    {
        /// <summary>Grid width in cells.</summary>
        public const int GridWidth = 32;

        /// <summary>Grid height in cells.</summary>
        public const int GridHeight = 18;

        /// <summary>Cell size in logical pixels.</summary>
        public const int CellSize = 32;

        /// <summary>Initial tick interval in seconds.</summary>
        public const float InitialTickSeconds = 0.16f;

        /// <summary>Minimum tick interval in seconds.</summary>
        public const float MinimumTickSeconds = 0.07f;

        /// <summary>
        /// The snake point
        /// </summary>
        private readonly List<SnakePoint> _snake = new List<SnakePoint>();
        /// <summary>
        /// The snake point
        /// </summary>
        private readonly List<SnakePoint> _pendingDirections = new List<SnakePoint>();
        /// <summary>
        /// The tick timer
        /// </summary>
        private float _tickTimer;
        /// <summary>
        /// The direction
        /// </summary>
        private int _directionX = 1;
        /// <summary>
        /// The direction
        /// </summary>
        private int _directionY;
        /// <summary>
        /// The random state
        /// </summary>
        private uint _randomState = 0x1234567u;

        /// <summary>Initializes the Snake game in the main menu.</summary>
        public SnakeGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = SnakeScreen.Menu;
            ResetState(20261227u);
        }

        /// <summary>Gets the current screen.</summary>
        public SnakeScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best score in the current session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets the food position.</summary>
        public SnakePoint Food { get; private set; }

        /// <summary>Gets the snake cells, head first.</summary>
        public IReadOnlyList<SnakePoint> Snake => _snake;

        /// <summary>Gets the current horizontal movement direction.</summary>
        public int DirectionX => _directionX;

        /// <summary>Gets the current vertical movement direction.</summary>
        public int DirectionY => _directionY;

        /// <summary>Gets the current tick interval in seconds.</summary>
        public float TickSeconds => Math.Max(MinimumTickSeconds, InitialTickSeconds - Score * 0.004f);

        /// <summary>Gets the most recent gameplay event.</summary>
        public SnakeEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate of the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate of the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Starts a fresh run using the latest session best score.</summary>
        public void StartGame()
        {
            ResetState(20261227u + (uint) BestScore);
            LastEvent = SnakeEvent.None;
            Screen = SnakeScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = SnakeScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == SnakeScreen.Playing)
            {
                Screen = SnakeScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == SnakeScreen.Paused)
            {
                Screen = SnakeScreen.Playing;
            }
        }

        /// <summary>Queues a direction change, ignoring reversals and duplicate entries.</summary>
        /// <param name="dx">Horizontal delta in {-1, 0, 1}.</param>
        /// <param name="dy">Vertical delta in {-1, 0, 1}.</param>
        public void QueueDirection(int dx, int dy)
        {
            if (Math.Abs(dx) + Math.Abs(dy) != 1)
            {
                return;
            }

            int lastX = _directionX;
            int lastY = _directionY;
            if (_pendingDirections.Count > 0)
            {
                SnakePoint last = _pendingDirections[_pendingDirections.Count - 1];
                lastX = last.X;
                lastY = last.Y;
            }

            if (dx == -lastX && dy == -lastY)
            {
                return;
            }

            if (dx == lastX && dy == lastY)
            {
                return;
            }

            if (_pendingDirections.Count < 3)
            {
                _pendingDirections.Add(new SnakePoint(dx, dy));
            }
        }

        /// <summary>Advances the simulation by one time step.</summary>
        /// <param name="deltaTime">Elapsed seconds.</param>
        public void Update(float deltaTime)
        {
            if (Screen != SnakeScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            LastEvent = SnakeEvent.None;
            _tickTimer += deltaTime;
            while (_tickTimer >= TickSeconds && Screen == SnakeScreen.Playing)
            {
                _tickTimer -= TickSeconds;
                Step();
            }
        }

        /// <summary>Advances the snake by one cell.</summary>
        public void Step()
        {
            if (Screen != SnakeScreen.Playing)
            {
                return;
            }

            if (_pendingDirections.Count > 0)
            {
                SnakePoint nextDirection = _pendingDirections[0];
                _pendingDirections.RemoveAt(0);
                _directionX = nextDirection.X;
                _directionY = nextDirection.Y;
            }

            SnakePoint head = _snake[0];
            SnakePoint next = new SnakePoint(head.X + _directionX, head.Y + _directionY);
            if (next.X < 0 || next.X >= GridWidth || next.Y < 0 || next.Y >= GridHeight)
            {
                EndRun();
                return;
            }

            bool growing = next.Equals(Food);
            int limit = growing ? _snake.Count : _snake.Count - 1;
            for (int i = 0; i < limit; i++)
            {
                if (_snake[i].Equals(next))
                {
                    EndRun();
                    return;
                }
            }

            _snake.Insert(0, next);
            if (growing)
            {
                Score += 10;
                LastEvent = SnakeEvent.Eat;
                LastEventX = next.X * CellSize + CellSize * 0.5f;
                LastEventY = next.Y * CellSize + CellSize * 0.5f;
                if (Score > BestScore)
                {
                    BestScore = Score;
                }

                SpawnFood();
            }
            else
            {
                _snake.RemoveAt(_snake.Count - 1);
            }
        }

        /// <summary>Sets the food position for deterministic tests.</summary>
        /// <param name="food">Food cell.</param>
        internal void SetFoodForTest(SnakePoint food)
        {
            Food = food;
        }

        /// <summary>
        /// Ends the run
        /// </summary>
        private void EndRun()
        {
            LastEvent = SnakeEvent.Die;
            SnakePoint head = _snake.Count > 0 ? _snake[0] : new SnakePoint(0, 0);
            LastEventX = head.X * CellSize + CellSize * 0.5f;
            LastEventY = head.Y * CellSize + CellSize * 0.5f;
            Screen = SnakeScreen.GameOver;
            GameOverMenu.Select(0);
        }

        /// <summary>
        /// Resets the state using the specified seed
        /// </summary>
        /// <param name="seed">The seed</param>
        private void ResetState(uint seed)
        {
            _snake.Clear();
            _pendingDirections.Clear();
            _directionX = 1;
            _directionY = 0;
            _tickTimer = 0f;
            Score = 0;
            _randomState = seed == 0u ? 1u : seed;
            int centerX = GridWidth / 2;
            int centerY = GridHeight / 2;
            _snake.Add(new SnakePoint(centerX, centerY));
            _snake.Add(new SnakePoint(centerX - 1, centerY));
            _snake.Add(new SnakePoint(centerX - 2, centerY));
            SpawnFood();
        }

        /// <summary>
        /// Spawns the food
        /// </summary>
        private void SpawnFood()
        {
            for (int attempt = 0; attempt < 256; attempt++)
            {
                int x = (int) (NextRandom() % GridWidth);
                int y = (int) (NextRandom() % GridHeight);
                SnakePoint candidate = new SnakePoint(x, y);
                bool occupied = false;
                for (int i = 0; i < _snake.Count; i++)
                {
                    if (_snake[i].Equals(candidate))
                    {
                        occupied = true;
                        break;
                    }
                }

                if (!occupied)
                {
                    Food = candidate;
                    return;
                }
            }

            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    SnakePoint candidate = new SnakePoint(x, y);
                    bool occupied = false;
                    for (int i = 0; i < _snake.Count; i++)
                    {
                        if (_snake[i].Equals(candidate))
                        {
                            occupied = true;
                            break;
                        }
                    }

                    if (!occupied)
                    {
                        Food = candidate;
                        return;
                    }
                }
            }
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
