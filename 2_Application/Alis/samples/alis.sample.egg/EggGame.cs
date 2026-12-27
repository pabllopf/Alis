// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EggGame.cs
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

namespace Alis.Sample.Egg
{
    /// <summary>
    ///     Identifies which screen the Egg sample is showing.
    /// </summary>
    public enum EggScreen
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
    ///     Identifies the kind of falling object in the Egg catcher game.
    /// </summary>
    public enum EggItemKind
    {
        /// <summary>Standard egg worth points.</summary>
        Egg,

        /// <summary>Golden yolk worth more points.</summary>
        Yolk,

        /// <summary>Egg white worth a small bonus.</summary>
        White,

        /// <summary>Glass shard that costs one life.</summary>
        Glass
    }

    /// <summary>
    ///     One falling object in the Egg catcher game.
    /// </summary>
    public sealed class EggItem
    {
        /// <summary>Gets or sets the center X coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the center Y coordinate.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets the item size.</summary>
        public float Size { get; set; }

        /// <summary>Gets or sets the fall speed.</summary>
        public float Speed { get; set; }

        /// <summary>Gets or sets the item kind.</summary>
        public EggItemKind Kind { get; set; }
    }

    /// <summary>
    ///     Deterministic Egg catcher simulation: move a frying pan to catch eggs and golden
    ///     yolks while avoiding glass shards, with lives, score and menu states.
    /// </summary>
    public sealed class EggGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Pan width in logical pixels.</summary>
        public const float PanWidth = 230f;

        /// <summary>Pan height in logical pixels.</summary>
        public const float PanHeight = 92f;

        /// <summary>Pan center Y coordinate.</summary>
        public const float PanY = 602f;

        /// <summary>Pan movement speed in logical pixels per second.</summary>
        public const float PanSpeed = 620f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        private readonly List<EggItem> _items = new List<EggItem>();
        private float _spawnTimer;
        private float _elapsed;
        private uint _randomState = 0xE6612345u;

        /// <summary>Initializes the game in the main menu.</summary>
        public EggGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = EggScreen.Menu;
            PanX = DesignWidth * 0.5f;
        }

        /// <summary>Gets the current screen.</summary>
        public EggScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the pan center X coordinate.</summary>
        public float PanX { get; private set; }

        /// <summary>Gets the current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets the best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets elapsed seconds in the current run.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets active falling items.</summary>
        public IReadOnlyList<EggItem> Items => _items;

        /// <summary>Gets the last collected item kind, or null when nothing was caught yet.</summary>
        public EggItemKind? LastCatch { get; private set; }

        /// <summary>Starts a new run.</summary>
        public void StartGame()
        {
            _items.Clear();
            _elapsed = 0f;
            _spawnTimer = 0.35f;
            Score = 0;
            Lives = InitialLives;
            PanX = DesignWidth * 0.5f;
            LastCatch = null;
            Screen = EggScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = EggScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active run.</summary>
        public void Pause()
        {
            if (Screen == EggScreen.Playing)
            {
                Screen = EggScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == EggScreen.Paused)
            {
                Screen = EggScreen.Playing;
            }
        }

        /// <summary>Advances the game by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveLeft">Left input state.</param>
        /// <param name="moveRight">Right input state.</param>
        public void Update(float deltaTime, bool moveLeft, bool moveRight)
        {
            if (Screen != EggScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            float direction = (moveRight ? 1f : 0f) - (moveLeft ? 1f : 0f);
            PanX += direction * PanSpeed * deltaTime;
            float half = PanWidth * 0.5f;
            if (PanX < half)
            {
                PanX = half;
            }
            else if (PanX > DesignWidth - half)
            {
                PanX = DesignWidth - half;
            }

            _spawnTimer -= deltaTime;
            while (_spawnTimer <= 0f)
            {
                SpawnRandomItem();
                _spawnTimer += Math.Max(0.3f, 0.82f - _elapsed * 0.018f);
            }

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                EggItem item = _items[i];
                item.Y += item.Speed * deltaTime;
                if (item.Y - item.Size * 0.5f > DesignHeight)
                {
                    _items.RemoveAt(i);
                    continue;
                }

                if (OverlapsPan(item))
                {
                    _items.RemoveAt(i);
                    ApplyCatch(item.Kind);
                    if (Screen == EggScreen.GameOver)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>Adds a deterministic falling item for tests or scripted spawns.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="speed">Fall speed.</param>
        /// <param name="kind">Item kind.</param>
        internal void SpawnItem(float x, float y, float speed, EggItemKind kind)
        {
            float size = kind == EggItemKind.White ? 38f : kind == EggItemKind.Glass ? 42f : 52f;
            _items.Add(new EggItem { X = x, Y = y, Speed = speed, Size = size, Kind = kind });
        }

        /// <summary>Removes all falling items for deterministic tests.</summary>
        internal void ClearItemsForTest()
        {
            _items.Clear();
        }

        private void ApplyCatch(EggItemKind kind)
        {
            LastCatch = kind;
            if (kind == EggItemKind.Glass)
            {
                Lives--;
                if (Lives <= 0)
                {
                    Lives = 0;
                    Screen = EggScreen.GameOver;
                    GameOverMenu.Select(0);
                }

                return;
            }

            if (kind == EggItemKind.Egg)
            {
                Score += 10;
            }
            else if (kind == EggItemKind.Yolk)
            {
                Score += 25;
            }
            else
            {
                Score += 5;
            }

            if (Score > BestScore)
            {
                BestScore = Score;
            }
        }

        private bool OverlapsPan(EggItem item)
        {
            float dx = Math.Abs(item.X - PanX);
            float dy = Math.Abs(item.Y - PanY);
            return dx <= (PanWidth * 0.5f + item.Size * 0.35f) &&
                   dy <= (PanHeight * 0.5f + item.Size * 0.4f);
        }

        private void SpawnRandomItem()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            float x = 80f + (float) (_randomState % 10000) / 10000f * (DesignWidth - 160f);
            int roll = (int) (NextRandom() % 100);
            EggItemKind kind;
            if (roll < 44)
            {
                kind = EggItemKind.Egg;
            }
            else if (roll < 70)
            {
                kind = EggItemKind.White;
            }
            else if (roll < 88)
            {
                kind = EggItemKind.Yolk;
            }
            else
            {
                kind = EggItemKind.Glass;
            }

            float speed = ((kind == EggItemKind.Glass ? 220f : 150f) + _elapsed * 3.2f);
            SpawnItem(x, -40f, speed, kind);
        }

        private uint NextRandom()
        {
            _randomState = _randomState * 1664525u + 1013904223u;
            return _randomState;
        }
    }
}
