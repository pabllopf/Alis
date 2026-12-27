// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KingGame.cs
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

namespace Alis.Sample.King.Platform
{
    /// <summary>
    ///     Identifies which screen the King Platform sample is showing.
    /// </summary>
    public enum KingScreen
    {
        /// <summary>Main menu.</summary>
        Menu,

        /// <summary>Active level.</summary>
        Playing,

        /// <summary>Paused level.</summary>
        Paused,

        /// <summary>Failed run.</summary>
        GameOver,

        /// <summary>Completed level.</summary>
        Victory
    }

    /// <summary>
    ///     Axis-aligned platform rectangle in world coordinates.
    /// </summary>
    public sealed class KingPlat
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets height.</summary>
        public float Height { get; set; }
    }

    /// <summary>
    ///     Collectible coin placed in the platformer level.
    /// </summary>
    public sealed class KingCoin
    {
        /// <summary>Gets or sets center X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets center Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets whether the coin was collected.</summary>
        public bool Collected { get; set; }
    }

    /// <summary>
    ///     Patrolling enemy placed in the platformer level.
    /// </summary>
    public sealed class KingEnemy
    {
        /// <summary>Gets or sets left X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets top Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets patrol minimum X.</summary>
        public float MinX { get; set; }

        /// <summary>Gets or sets patrol maximum X.</summary>
        public float MaxX { get; set; }

        /// <summary>Gets or sets horizontal velocity.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets whether the enemy is alive.</summary>
        public bool Alive { get; set; } = true;
    }

    /// <summary>
    ///     Pure platformer simulation with jumping, platforms, patrolling enemies, coins,
    ///     lives, checkpoints, goal detection and menu state.
    /// </summary>
    public sealed class KingGame
    {
        /// <summary>Logical viewport width.</summary>
        public const float ViewWidth = 1280f;

        /// <summary>Logical viewport height.</summary>
        public const float ViewHeight = 720f;

        /// <summary>World width.</summary>
        public const float WorldWidth = 2500f;

        /// <summary>Player collision width.</summary>
        public const float PlayerWidth = 48f;

        /// <summary>Player collision height.</summary>
        public const float PlayerHeight = 64f;

        /// <summary>Player horizontal speed.</summary>
        public const float PlayerSpeed = 350f;

        /// <summary>Jump impulse velocity.</summary>
        public const float JumpVelocity = -900f;

        /// <summary>Gravity acceleration.</summary>
        public const float Gravity = 2350f;

        /// <summary>Initial lives.</summary>
        public const int InitialLives = 3;

        private readonly List<KingPlat> _platforms = new List<KingPlat>();
        private readonly List<KingCoin> _coins = new List<KingCoin>();
        private readonly List<KingEnemy> _enemies = new List<KingEnemy>();
        private float _invulnerable;
        private float _spawnX = 120f;
        private float _spawnY = 500f;

        /// <summary>Initializes the platformer level and menus.</summary>
        public KingGame()
        {
            MainMenu = new UiMenu(new[] { "Play", "Quit" });
            PauseMenu = new UiMenu(new[] { "Resume", "Restart", "Main Menu" });
            GameOverMenu = new UiMenu(new[] { "Try Again", "Main Menu" });
            VictoryMenu = new UiMenu(new[] { "Play Again", "Main Menu" });
            Screen = KingScreen.Menu;
            BuildLevel();
            ResetPlayer();
            PlayerX = _spawnX;
            PlayerY = _spawnY;
        }

        /// <summary>Gets the current screen.</summary>
        public KingScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets player left X.</summary>
        public float PlayerX { get; private set; }

        /// <summary>Gets player top Y.</summary>
        public float PlayerY { get; private set; }

        /// <summary>Gets player horizontal velocity.</summary>
        public float PlayerVx { get; private set; }

        /// <summary>Gets player vertical velocity.</summary>
        public float PlayerVy { get; private set; }

        /// <summary>Gets whether the player is standing on a platform.</summary>
        public bool IsGrounded { get; private set; }

        /// <summary>Gets remaining lives.</summary>
        public int Lives { get; private set; } = InitialLives;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets camera left X clamped to the world.</summary>
        public float CameraX { get; private set; }

        /// <summary>Gets platform rectangles.</summary>
        public IReadOnlyList<KingPlat> Platforms => _platforms;

        /// <summary>Gets collectible coins.</summary>
        public IReadOnlyList<KingCoin> Coins => _coins;

        /// <summary>Gets patrolling enemies.</summary>
        public IReadOnlyList<KingEnemy> Enemies => _enemies;

        /// <summary>Gets or sets the goal rectangle left X.</summary>
        public float GoalX { get; private set; } = 2360f;

        /// <summary>Starts a fresh run.</summary>
        public void StartGame()
        {
            Score = 0;
            Lives = InitialLives;
            _invulnerable = 0f;
            _spawnX = 120f;
            _spawnY = 500f;
            ResetPlayer();
            foreach (KingCoin coin in _coins)
            {
                coin.Collected = false;
            }

            foreach (KingEnemy enemy in _enemies)
            {
                enemy.Alive = true;
            }

            Screen = KingScreen.Playing;
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = KingScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses an active run.</summary>
        public void Pause()
        {
            if (Screen == KingScreen.Playing)
            {
                Screen = KingScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused run.</summary>
        public void Resume()
        {
            if (Screen == KingScreen.Paused)
            {
                Screen = KingScreen.Playing;
            }
        }

        /// <summary>Advances the level by one frame.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveLeft">Left input.</param>
        /// <param name="moveRight">Right input.</param>
        /// <param name="jumpPressed">True on the frame jump is pressed.</param>
        public void Update(float deltaTime, bool moveLeft, bool moveRight, bool jumpPressed)
        {
            if (Screen != KingScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            float direction = (moveRight ? 1f : 0f) - (moveLeft ? 1f : 0f);
            PlayerVx = direction * PlayerSpeed;
            if (jumpPressed && IsGrounded)
            {
                PlayerVy = JumpVelocity;
                IsGrounded = false;
            }

            float previousBottom = PlayerY + PlayerHeight;
            PlayerX += PlayerVx * deltaTime;
            if (PlayerX < 0f)
            {
                PlayerX = 0f;
            }
            else if (PlayerX + PlayerWidth > WorldWidth)
            {
                PlayerX = WorldWidth - PlayerWidth;
            }

            PlayerVy = Math.Min(1400f, PlayerVy + Gravity * deltaTime);
            PlayerY += PlayerVy * deltaTime;
            IsGrounded = false;
            float newBottom = PlayerY + PlayerHeight;
            for (int i = 0; i < _platforms.Count; i++)
            {
                KingPlat platform = _platforms[i];
                bool horizontal = PlayerX + PlayerWidth > platform.X && PlayerX < platform.X + platform.Width;
                if (!horizontal)
                {
                    continue;
                }

                if (PlayerVy >= 0f && previousBottom <= platform.Y + 12f && newBottom >= platform.Y && PlayerY < platform.Y)
                {
                    PlayerY = platform.Y - PlayerHeight;
                    PlayerVy = 0f;
                    IsGrounded = true;
                    _spawnX = PlayerX;
                    _spawnY = Math.Max(80f, PlayerY - 16f);
                    newBottom = PlayerY + PlayerHeight;
                }
            }

            UpdateEnemies(deltaTime);
            CollectCoins();
            CheckEnemyCollisions();
            if (Screen != KingScreen.Playing)
            {
                return;
            }

            if (PlayerY > ViewHeight + 180f)
            {
                DamagePlayer();
                if (Screen == KingScreen.Playing)
                {
                    ResetPlayer();
                }
            }

            if (PlayerX + PlayerWidth >= GoalX && PlayerY + PlayerHeight > 360f && PlayerY < 650f)
            {
                if (Score > BestScore)
                {
                    BestScore = Score;
                }

                Screen = KingScreen.Victory;
                VictoryMenu.Select(0);
            }

            float targetCamera = PlayerX - ViewWidth * 0.4f;
            if (targetCamera < 0f)
            {
                targetCamera = 0f;
            }
            else if (targetCamera > WorldWidth - ViewWidth)
            {
                targetCamera = WorldWidth - ViewWidth;
            }

            CameraX = targetCamera;
        }

        /// <summary>Sets the player state for deterministic tests.</summary>
        /// <param name="x">Left X.</param>
        /// <param name="y">Top Y.</param>
        /// <param name="vx">Horizontal velocity.</param>
        /// <param name="vy">Vertical velocity.</param>
        internal void SetPlayerForTest(float x, float y, float vx = 0f, float vy = 0f)
        {
            PlayerX = x;
            PlayerY = y;
            PlayerVx = vx;
            PlayerVy = vy;
            IsGrounded = false;
            _invulnerable = 0f;
        }

        private void ResetPlayer()
        {
            PlayerX = _spawnX;
            PlayerY = _spawnY;
            PlayerVx = 0f;
            PlayerVy = 0f;
            IsGrounded = false;
        }

        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                KingEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                enemy.X += enemy.Vx * deltaTime;
                if (enemy.X < enemy.MinX)
                {
                    enemy.X = enemy.MinX;
                    enemy.Vx = Math.Abs(enemy.Vx);
                }
                else if (enemy.X > enemy.MaxX)
                {
                    enemy.X = enemy.MaxX;
                    enemy.Vx = -Math.Abs(enemy.Vx);
                }
            }
        }

        private void CollectCoins()
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                KingCoin coin = _coins[i];
                if (coin.Collected)
                {
                    continue;
                }

                float dx = Math.Abs(coin.X - (PlayerX + PlayerWidth * 0.5f));
                float dy = Math.Abs(coin.Y - (PlayerY + PlayerHeight * 0.5f));
                if (dx <= 38f && dy <= 48f)
                {
                    coin.Collected = true;
                    Score += 10;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }
            }
        }

        private void CheckEnemyCollisions()
        {
            if (_invulnerable > 0f)
            {
                return;
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                KingEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                bool overlap = PlayerX + PlayerWidth > enemy.X &&
                               PlayerX < enemy.X + 48f &&
                               PlayerY + PlayerHeight > enemy.Y &&
                               PlayerY < enemy.Y + 48f;
                if (!overlap)
                {
                    continue;
                }

                bool stomp = PlayerVy > 0f && PlayerY + PlayerHeight - PlayerVy * 0.03f <= enemy.Y + 22f;
                if (stomp)
                {
                    enemy.Alive = false;
                    PlayerVy = JumpVelocity * 0.62f;
                    Score += 25;
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }

                    return;
                }

                DamagePlayer();
                return;
            }
        }

        private void DamagePlayer()
        {
            Lives--;
            _invulnerable = 1.6f;
            if (Lives <= 0)
            {
                Lives = 0;
                Screen = KingScreen.GameOver;
                GameOverMenu.Select(0);
            }
        }

        private void BuildLevel()
        {
            _platforms.Add(new KingPlat { X = 0f, Y = 620f, Width = 520f, Height = 100f });
            _platforms.Add(new KingPlat { X = 650f, Y = 620f, Width = 520f, Height = 100f });
            _platforms.Add(new KingPlat { X = 1300f, Y = 620f, Width = 520f, Height = 100f });
            _platforms.Add(new KingPlat { X = 1950f, Y = 620f, Width = 550f, Height = 100f });
            _platforms.Add(new KingPlat { X = 300f, Y = 470f, Width = 220f, Height = 32f });
            _platforms.Add(new KingPlat { X = 820f, Y = 430f, Width = 240f, Height = 32f });
            _platforms.Add(new KingPlat { X = 1420f, Y = 450f, Width = 220f, Height = 32f });
            _platforms.Add(new KingPlat { X = 1880f, Y = 410f, Width = 230f, Height = 32f });

            AddCoin(360f, 416f);
            AddCoin(420f, 416f);
            AddCoin(880f, 376f);
            AddCoin(960f, 376f);
            AddCoin(1500f, 396f);
            AddCoin(1960f, 356f);
            AddCoin(2040f, 356f);
            AddCoin(2260f, 550f);

            _enemies.Add(new KingEnemy { X = 760f, Y = 572f, MinX = 700f, MaxX = 1080f, Vx = 110f });
            _enemies.Add(new KingEnemy { X = 1450f, Y = 572f, MinX = 1360f, MaxX = 1740f, Vx = -130f });
            _enemies.Add(new KingEnemy { X = 2090f, Y = 572f, MinX = 1990f, MaxX = 2280f, Vx = 140f });
        }

        private void AddCoin(float x, float y)
        {
            _coins.Add(new KingCoin { X = x, Y = y });
        }
    }
}
