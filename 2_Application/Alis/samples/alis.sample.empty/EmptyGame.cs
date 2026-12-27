// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmptyGame.cs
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

namespace Alis.Sample.Empty
{
    /// <summary>
    ///     Identifies which screen the starter sample is showing.
    /// </summary>
    public enum EmptyScreen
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
    ///     Falling collectible or hazard used by the starter arcade sample.
    /// </summary>
    public sealed class EmptyItem
    {
        /// <summary>Gets or sets the center X coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the center Y coordinate.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the item size in logical pixels.</summary>
        public float Size { get; set; }

        /// <summary>Gets or sets the fall speed in logical pixels per second.</summary>
        public float Speed { get; set; }

        /// <summary>Gets or sets whether the item is a collectible star instead of a hazard.</summary>
        public bool IsStar { get; set; }
    }

    /// <summary>
    ///     Pure deterministic dodge-and-collect starter game demonstrating the minimal playable
    ///     sample structure: menu, movement, spawning, collision, score, lives and pause.
    /// </summary>
    public sealed class EmptyGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Player visual size in logical pixels.</summary>
        public const float PlayerSize = 96f;

        /// <summary>Horizontal movement speed in logical pixels per second.</summary>
        public const float PlayerSpeed = 560f;

        /// <summary>Player fixed vertical center.</summary>
        public const float PlayerY = 590f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        /// <summary>Points awarded for a star.</summary>
        public const int StarPoints = 10;

        private readonly List<EmptyItem> _items = new List<EmptyItem>();
        private float _spawnTimer;
        private float _elapsed;
        private uint _randomState = 0xABCD1234u;

        /// <summary>Initializes the starter game in the main menu.</summary>
        public EmptyGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = EmptyScreen.Menu;
            PlayerX = DesignWidth * 0.5f;
        }

        /// <summary>Gets the current screen.</summary>
        public EmptyScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the player center X coordinate.</summary>
        public float PlayerX { get; private set; }

        /// <summary>Gets the current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets active falling items.</summary>
        public IReadOnlyList<EmptyItem> Items => _items;

        /// <summary>Gets elapsed play time in seconds.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Starts a fresh run.</summary>
        public void StartGame()
        {
            _items.Clear();
            _spawnTimer = 0.25f;
            _elapsed = 0f;
            Score = 0;
            Lives = InitialLives;
            PlayerX = DesignWidth * 0.5f;
            Screen = EmptyScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = EmptyScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active run.</summary>
        public void Pause()
        {
            if (Screen == EmptyScreen.Playing)
            {
                Screen = EmptyScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == EmptyScreen.Paused)
            {
                Screen = EmptyScreen.Playing;
            }
        }

        /// <summary>Advances the run by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveLeft">True while moving left.</param>
        /// <param name="moveRight">True while moving right.</param>
        public void Update(float deltaTime, bool moveLeft, bool moveRight)
        {
            if (Screen != EmptyScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            float direction = (moveRight ? 1f : 0f) - (moveLeft ? 1f : 0f);
            PlayerX += direction * PlayerSpeed * deltaTime;
            float half = PlayerSize * 0.5f;
            if (PlayerX < half)
            {
                PlayerX = half;
            }
            else if (PlayerX > DesignWidth - half)
            {
                PlayerX = DesignWidth - half;
            }

            _spawnTimer -= deltaTime;
            while (_spawnTimer <= 0f)
            {
                SpawnRandomItem();
                _spawnTimer += Math.Max(0.34f, 0.85f - _elapsed * 0.018f);
            }

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                EmptyItem item = _items[i];
                item.Y += item.Speed * deltaTime;
                if (item.Y - item.Size * 0.5f > DesignHeight)
                {
                    _items.RemoveAt(i);
                    continue;
                }

                if (OverlapsPlayer(item))
                {
                    _items.RemoveAt(i);
                    if (item.IsStar)
                    {
                        Score += StarPoints;
                        if (Score > BestScore)
                        {
                            BestScore = Score;
                        }
                    }
                    else
                    {
                        Lives--;
                        if (Lives <= 0)
                        {
                            Lives = 0;
                            Screen = EmptyScreen.GameOver;
                            GameOverMenu.Select(0);
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>Adds a deterministic item for tests or scripted waves.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="speed">Fall speed.</param>
        /// <param name="isStar">True for a star.</param>
        internal void SpawnItem(float x, float y, float speed, bool isStar)
        {
            float size = isStar ? 34f : 42f;
            _items.Add(new EmptyItem { X = x, Y = y, Speed = speed, Size = size, IsStar = isStar });
        }

        private bool OverlapsPlayer(EmptyItem item)
        {
            float dx = Math.Abs(item.X - PlayerX);
            float dy = Math.Abs(item.Y - PlayerY);
            float reach = (item.Size + PlayerSize) * 0.42f;
            return dx <= reach && dy <= reach;
        }

        private void SpawnRandomItem()
        {
            float margin = 60f;
            float x = margin + (float) (NextRandom() % 10000) / 10000f * (DesignWidth - margin * 2f);
            bool star = NextRandom() % 100 < 62;
            float speed = (star ? 120f : 165f) + _elapsed * 2.4f;
            SpawnItem(x, -40f, speed, star);
        }

        private uint NextRandom()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            return _randomState;
        }
    }
}
